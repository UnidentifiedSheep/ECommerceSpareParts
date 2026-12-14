using System.Diagnostics;
using System.Globalization;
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
using Search.Reader.Persistence.Telemetry;
using Directory = Lucene.Net.Store.Directory;

namespace Search.Reader.Persistence.Indexing;

internal sealed class ReplicaIndex<TEntity> : IReplicaIndex, IHostedService, IDisposable
	where TEntity : class
{
	// ReSharper disable once StaticMemberInGenericType
	private static readonly ISet<string> SourceField = new HashSet<string> { IndexFieldNames.Source };

	private readonly IndexSchema<TEntity> _schema;
	private readonly IWriterReplicatorFactory _replicatorFactory;
	private readonly SearchReaderOptions _options;
	private readonly ILogger<ReplicaIndex<TEntity>> _logger;
	private readonly SearchReaderTelemetry _telemetry;
	private readonly TimeProvider _timeProvider;
	private readonly TagList _indexTags;
	private readonly Directory _directory;
	private readonly System.Threading.Lock _refreshLock = new();
	private SearcherManager? _searchers;
	private ReplicationClient? _client;
	private int _consecutiveFailures;

	public ReplicaIndex(
		IndexSchema<TEntity> schema,
		IWriterReplicatorFactory replicatorFactory,
		IOptions<SearchReaderOptions> options,
		SearchReaderTelemetry telemetry,
		TimeProvider timeProvider,
		ILogger<ReplicaIndex<TEntity>> logger)
	{
		_schema = schema;
		_replicatorFactory = replicatorFactory;
		_options = options.Value;
		_telemetry = telemetry;
		_timeProvider = timeProvider;
		_logger = logger;
		_indexTags = new TagList { { "index", schema.IndexName } };
		_directory = FSDirectory.Open(new DirectoryInfo(Path.Combine(_options.IndexPath, schema.VersionedName)));
		if (DirectoryReader.IndexExists(_directory))
			_searchers = new SearcherManager(_directory, null);
	}

	public string Name => _schema.VersionedName;

	public bool IsReady => _searchers is not null;

	public IndexSchema<TEntity> Schema => _schema;

	internal SearchReaderTelemetry Telemetry => _telemetry;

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
		var sessionsRoot = Path.Combine(_options.IndexPath, ".sessions");
		DeleteStaleDirectories(_options.IndexPath);
		DeleteStaleDirectories(sessionsRoot);
		var sessions = Path.Combine(sessionsRoot, Name);
		_client = new LoggingReplicationClient(
			new ObservedReplicator(_replicatorFactory.Create(Name), OnPolled),
			new IndexReplicationHandler(_directory, OnRevisionReady),
			new PerSessionDirectoryFactory(sessions),
			Name,
			_logger,
			OnReplicationFailed);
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

	private void DeleteStaleDirectories(string root)
	{
		foreach (var path in StaleIndexDirectories.Find(root, _schema))
			try
			{
				System.IO.Directory.Delete(path, recursive: true);
				_logger.LogInformation("Stale index directory {Path} deleted.", path);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				_logger.LogWarning(exception, "Failed to delete stale index directory {Path}.", path);
			}
	}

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
				_searchers.MaybeRefreshBlocking();

			RecordReplicationDelay();
		}
	}

	private void RecordReplicationDelay()
	{
		var searchers = _searchers!;
		var searcher = searchers.Acquire();
		try
		{
			if (searcher.IndexReader is not DirectoryReader reader) return;
			var commit = reader.IndexCommit;
			if (!commit.UserData.TryGetValue(IndexCommitData.CommittedAt, out var value) ||
				!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var committedAt))
				return;
			var delay = _timeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(committedAt);
			_telemetry.ReplicationDelay.Record(delay.TotalSeconds, _indexTags);
			_logger.LogDebug(
				"Index {IndexName} updated to generation {Generation} with delay {DelayMs} ms.",
				Name,
				commit.Generation,
				(long)delay.TotalMilliseconds);
		}
		finally
		{
			searchers.Release(searcher);
		}
	}

	private void OnPolled()
	{
		var failures = Interlocked.Exchange(ref _consecutiveFailures, 0);
		if (failures > 0)
			_logger.LogInformation(
				"Replication of index {IndexName} recovered after {Failures} failed attempts.",
				Name,
				failures);
	}

	private void OnReplicationFailed()
	{
		Interlocked.Increment(ref _consecutiveFailures);
		_telemetry.ReplicationFailures.Add(1, _indexTags);
	}
}
