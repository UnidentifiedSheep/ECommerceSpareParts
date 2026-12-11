using Lucene.Net.Search;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Models.Searching;

namespace Search.Reader.Persistence.Execution;

internal static class SearchPages
{
	public static SearchResult<TEntity> Execute<TEntity>(
		ReplicaIndex<TEntity> index,
		SearchRequest request,
		IEntityHighlighter<TEntity>? highlighter = null)
		where TEntity : class
	{
		var indexOrder = ReferenceEquals(request.Sort, Sort.INDEXORDER);
		using var activity = index.Telemetry.ActivitySource.StartActivity("search.query");
		activity?.SetTag("search.index", index.Schema.IndexName);
		activity?.SetTag("search.index_order", indexOrder);
		var result = index.Search(searcher => indexOrder
			? InIndexOrder(index, searcher, request, highlighter)
			: TopHits(index, searcher, request, highlighter));

		activity?.SetTag("search.total_hits", result.Total);
		return result;
	}

	private static SearchResult<TEntity> TopHits<TEntity>(
		ReplicaIndex<TEntity> index,
		IndexSearcher searcher,
		SearchRequest request,
		IEntityHighlighter<TEntity>? highlighter)
		where TEntity : class
	{
		var query = Visible(request.Query, index.Schema.Hidden);
		var pagination = request.Pagination;
		if (pagination.Size <= 0) return new SearchResult<TEntity>([], Count(searcher, query));

		var from = pagination.Page * pagination.Size;
		var docs = searcher.Search(query, null, from + pagination.Size, request.Sort, false, false);
		var hits = docs.ScoreDocs
			.Skip(from)
			.Select(hit => Hit(index, searcher, hit.Doc, request, highlighter))
			.ToArray();
		return new SearchResult<TEntity>(hits, docs.TotalHits);
	}

	private static SearchResult<TEntity> InIndexOrder<TEntity>(
		ReplicaIndex<TEntity> index,
		IndexSearcher searcher,
		SearchRequest request,
		IEntityHighlighter<TEntity>? highlighter)
		where TEntity : class
	{
		var hidden = index.Schema.Hidden;
		var query = Visible(request.Query, hidden);
		var total = request.Query is MatchAllDocsQuery
			? searcher.IndexReader.NumDocs - (hidden is null ? 0 : Count(searcher, hidden))
			: Count(searcher, query);
		var pagination = request.Pagination;
		if (pagination.Size <= 0) return new SearchResult<TEntity>([], total);

		var collector = new IndexOrderCollector(pagination.Page * pagination.Size, pagination.Size);
		searcher.Search(query, collector);
		var hits = collector.Docs
			.Select(doc => Hit(index, searcher, doc, request, highlighter))
			.ToArray();
		return new SearchResult<TEntity>(hits, total);
	}

	private static SearchHit<TEntity> Hit<TEntity>(
		ReplicaIndex<TEntity> index,
		IndexSearcher searcher,
		int doc,
		SearchRequest request,
		IEntityHighlighter<TEntity>? highlighter)
		where TEntity : class
	{
		var entity = index.Load(searcher, doc);
		return new SearchHit<TEntity>(
			entity,
			request.Highlight is { } highlight && highlighter is not null
				? highlighter.Highlight(entity, highlight)
				: null);
	}

	private static Query Visible(Query query, Query? hidden)
		=> hidden is null ? query : new BooleanQuery { { query, Occur.MUST }, { hidden, Occur.MUST_NOT } };

	private static long Count(IndexSearcher searcher, Query query)
	{
		var counter = new TotalHitCountCollector();
		searcher.Search(query, counter);
		return counter.TotalHits;
	}
}
