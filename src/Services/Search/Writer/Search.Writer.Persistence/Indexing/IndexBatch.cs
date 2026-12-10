using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Index;

namespace Search.Writer.Persistence.Indexing;

internal sealed class IndexBatch<TEntity>(IndexSchema<TEntity> schema, IndexWriter writer, SearcherManager searchers)
	where TEntity : class
{
	private readonly Dictionary<string, TEntity?> _pending = [];
	private bool _isSearcherStale;

	public bool HasChanges { get; private set; }

	public TEntity? Get(Term id)
	{
		if (_pending.TryGetValue(id.Text, out var pending)) return pending;
		if (_isSearcherStale)
		{
			searchers.MaybeRefreshBlocking();
			_isSearcherStale = false;
		}

		var searcher = searchers.Acquire();
		try
		{
			var hits = searcher.Search(new TermQuery(id), 1);
			return hits.TotalHits == 0 ? null : schema.FromDocument(searcher.Doc(hits.ScoreDocs[0].Doc));
		}
		finally
		{
			searchers.Release(searcher);
		}
	}

	public void Put(TEntity entity)
	{
		var id = schema.IdTerm(entity);
		writer.UpdateDocument(id, schema.ToDocument(entity));
		_pending[id.Text] = entity;
		HasChanges = true;
	}

	public void Delete(Term id)
	{
		writer.DeleteDocuments(id);
		_pending[id.Text] = null;
		HasChanges = true;
	}

	public long DeleteByQuery(Query query)
	{
		searchers.MaybeRefreshBlocking();
		var searcher = searchers.Acquire();
		long count;
		try
		{
			var collector = new TotalHitCountCollector();
			searcher.Search(query, collector);
			count = collector.TotalHits;
		}
		finally
		{
			searchers.Release(searcher);
		}

		if (count == 0) return 0;
		writer.DeleteDocuments(query);
		_pending.Clear();
		_isSearcherStale = true;
		HasChanges = true;
		return count;
	}
}
