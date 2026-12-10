using Lucene.Net.Index;
using Lucene.Net.Replicator;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Index;
using Search.Reader.Persistence.Interfaces;
using Directory = Lucene.Net.Store.Directory;

namespace Search.Reader.Persistence.Indexing;

internal sealed class ReplicaIndex<TEntity> : IReplicaIndex, IHostedService, IDisposable where TEntity : class
{
	// ReSharper disable once StaticMemberInGenericType
	private static readonly ISet<string> SourceField = new HashSet<string> { IndexFieldNames.Source };

	private readonly IndexSchema<TEntity> _schema;
	private readonly IWriterReplicatorFactory _replicatorFactory;
	private readonly SearchReaderOptions _options;
	private readonly ILogger<ReplicaIndex<TEntity>> _logger;
	private readonly Directory _directory;
	private readonly System.Threading.Lock _refreshLock = new();
	private SearcherManager? _searchers;
	private ReplicationClient? _client;

	public ReplicaIndex(
		IndexSchema<TEntity> schema,
		IWriterReplicatorFactory replicatorFactory,
		IOptions<SearchReaderOptions> options,
		ILogger<ReplicaIndex<TEntity>> logger)
	{
		_schema = schema;
		_replicatorFactory = replicatorFactory;
		_options = options.Value;
		_logger = logger;
		_directory = FSDirectory.Open(new DirectoryInfo(Path.Combine(_options.IndexPath, schema.VersionedName)));
		if (DirectoryReader.IndexExists(_directory))
			_searchers = new SearcherManager(_directory, null);
	}

	public string Name => _schema.VersionedName;

	public bool IsReady => _searchers is not null;

	public IndexSchema<TEntity> Schema => _schema;

	public T Search<T>(Func<IndexSearcher, T> search)
	{
		var searchers = _searchers
			?? throw new InvalidOperationException($"Index {Name} has not been replicated yet.");
		var searcher = searchers.Acquire();
		try
		{
			return search(searcher);
		}
		finally
		{
			searchers.Release(searcher);
		}
	}

	public TEntity Load(IndexSearcher searcher, int docId) => _schema.FromDocument(searcher.Doc(docId, SourceField));

	public Task StartAsync(CancellationToken cancellationToken)
	{
		var sessions = Path.Combine(_options.IndexPath, ".sessions", Name);
		_client = new LoggingReplicationClient(
			_replicatorFactory.Create(Name),
			new IndexReplicationHandler(_directory, OnRevisionReady),
			new PerSessionDirectoryFactory(sessions),
			Name,
			_logger);
		_client.StartUpdateThread((long)_options.PollInterval.TotalMilliseconds, $"replicate-{Name}");
		return Task.CompletedTask;
	}

	public Task StopAsync(CancellationToken cancellationToken)
	{
		_client?.StopUpdateThread();
		return Task.CompletedTask;
	}

	public void Dispose()
	{
		_client?.Dispose();
		_searchers?.Dispose();
		_directory.Dispose();
	}

	internal void UpdateNow() => _client?.UpdateNow();

	private void OnRevisionReady()
	{
		lock (_refreshLock)
		{
			if (_searchers is null)
			{
				_searchers = new SearcherManager(_directory, null);
				_logger.LogInformation("Index {IndexName} is ready.", Name);
			}
			else
				_searchers.MaybeRefresh();
		}
	}
}
