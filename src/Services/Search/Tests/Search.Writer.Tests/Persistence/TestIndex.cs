using Lucene.Net.Index;
using Lucene.Net.Store;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Index;
using Search.Writer.Persistence.Indexing;

namespace Search.Writer.Tests.Persistence;

internal sealed class TestIndex<TEntity> : IAsyncDisposable where TEntity : class
{
	private readonly string _root;
	private readonly IndexSchema<TEntity> _schema;

	private TestIndex(string root, IndexSchema<TEntity> schema, IndexHost<TEntity> host)
	{
		_root = root;
		_schema = schema;
		Host = host;
	}

	public IndexHost<TEntity> Host { get; private set; }

	public string Root => _root;

	public static async Task<TestIndex<TEntity>> Start(IndexSchema<TEntity> schema, Action<string>? prepareRoot = null)
	{
		var root = Path.Combine(Path.GetTempPath(), $"search-writer-tests-{Guid.NewGuid():N}");
		prepareRoot?.Invoke(root);
		var host = Create(root, schema);
		await host.StartAsync(CancellationToken.None);
		return new TestIndex<TEntity>(root, schema, host);
	}

	public async Task Restart()
	{
		await Stop();
		Host = Create(_root, _schema);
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

	private static IndexHost<TEntity> Create(string root, IndexSchema<TEntity> schema)
		=> new(
			schema,
			Options.Create(new SearchWriterOptions { IndexPath = root, PublishInterval = TimeSpan.Zero }),
			TimeProvider.System,
			NullLogger<IndexHost<TEntity>>.Instance);
}
