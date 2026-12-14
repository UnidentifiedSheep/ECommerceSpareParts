using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Search.Index.Analysis;

namespace Search.Index.Tests;

public sealed class InMemoryIndex<TEntity> : IDisposable where TEntity : class
{
	private readonly IndexSchema<TEntity> _schema;
	private readonly RAMDirectory _directory = new();
	private readonly IndexWriter _writer;

	public InMemoryIndex(IndexSchema<TEntity> schema, params TEntity[] entities)
	{
		_schema = schema;
		_writer = new IndexWriter(_directory, new IndexWriterConfig(CatalogueAnalyzers.Version, _schema.Analyzer));
		foreach (var entity in entities)
			Upsert(entity);
	}

	public void Upsert(TEntity entity) => _writer.UpdateDocument(_schema.IdTerm(entity), _schema.ToDocument(entity));

	public IReadOnlyList<TEntity> Search(Query query, Sort? sort = null)
	{
		using var reader = DirectoryReader.Open(_writer, applyAllDeletes: true);
		var searcher = new IndexSearcher(reader);
		var hits = sort is null ? searcher.Search(query, 100) : searcher.Search(query, 100, sort);
		return hits.ScoreDocs.Select(hit => _schema.FromDocument(searcher.Doc(hit.Doc))).ToArray();
	}

	public TResult Read<TResult>(Func<IndexReader, TResult> read)
	{
		using var reader = DirectoryReader.Open(_writer, applyAllDeletes: true);
		return read(reader);
	}

	public void Dispose()
	{
		_writer.Dispose();
		_directory.Dispose();
	}
}
