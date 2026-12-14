using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Index;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Interfaces;

namespace Search.Writer.Tests.Persistence;

internal sealed class TestIndex<TEntity> : IAsyncDisposable where TEntity : class
{
	private readonly string _root;
	private readonly IndexSchema<TEntity> _schema;
	private readonly IIndexReindexer<TEntity>? _reindexer;
	private readonly bool _reindexFromPreviousVersion;

	private TestIndex(
		string root,
		IndexSchema<TEntity> schema,
		IIndexReindexer<TEntity>? reindexer,
		bool reindexFromPreviousVersion,
		IndexHost<TEntity> host)
	{
		_root = root;
		_schema = schema;
		_reindexer = reindexer;
		_reindexFromPreviousVersion = reindexFromPreviousVersion;
		Host = host;
	}

	public IndexHost<TEntity> Host { get; private set; }

	public string Root => _root;

	public static async Task<TestIndex<TEntity>> Start(
		IndexSchema<TEntity> schema,
		Action<string>? prepareRoot = null,
		IIndexReindexer<TEntity>? reindexer = null,
		bool reindexFromPreviousVersion = true)
	{
		var root = Path.Combine(Path.GetTempPath(), $"search-writer-tests-{Guid.NewGuid():N}");
		prepareRoot?.Invoke(root);
		var host = Create(root, schema, reindexer, reindexFromPreviousVersion);
		await host.StartAsync(CancellationToken.None);
		return new TestIndex<TEntity>(root, schema, reindexer, reindexFromPreviousVersion, host);
	}

	public async Task Restart()
	{
		await Stop();
		Host = Create(_root, _schema, _reindexer, _reindexFromPreviousVersion);
		await Host.StartAsync(CancellationToken.None);
	}

	public IReadOnlyList<TEntity> ReadCommitted()
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(IndexDirectory));
		using var reader = DirectoryReader.Open(directory);
		var liveDocs = MultiFields.GetLiveDocs(reader);
		return Enumerable.Range(0, reader.MaxDoc)
			.Where(doc => liveDocs is null || liveDocs.Get(doc))
			.Select(doc => _schema.FromDocument(reader.Document(doc)))
			.ToArray();
	}

	public int Count(Query query)
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(IndexDirectory));
		using var reader = DirectoryReader.Open(directory);
		return new IndexSearcher(reader).Search(query, 1).TotalHits;
	}

	public IDictionary<string, string> ReadCommitData()
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(IndexDirectory));
		using var reader = DirectoryReader.Open(directory);
		return reader.IndexCommit.UserData;
	}

	public async ValueTask DisposeAsync()
	{
		await Stop();
		System.IO.Directory.Delete(_root, recursive: true);
	}

	private string IndexDirectory => Path.Combine(_root, _schema.VersionedName);

	private async Task Stop()
	{
		await Host.StopAsync(CancellationToken.None);
		Host.Dispose();
	}

	private static IndexHost<TEntity> Create(
		string root,
		IndexSchema<TEntity> schema,
		IIndexReindexer<TEntity>? reindexer,
		bool reindexFromPreviousVersion)
		=> new(
			schema,
			Options.Create(new SearchWriterOptions
			{
				IndexPath = root,
				PublishInterval = TimeSpan.Zero,
				ReindexFromPreviousVersion = reindexFromPreviousVersion
			}),
			TimeProvider.System,
			reindexer ?? new PreviousVersionReindexer<TEntity>(
				schema,
				NullLogger<PreviousVersionReindexer<TEntity>>.Instance),
			NullLogger<IndexHost<TEntity>>.Instance);
}
