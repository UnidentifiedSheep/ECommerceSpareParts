using Application.Common.Models;
using Lucene.Net.Search;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Indexing;

namespace Search.Reader.Persistence.Querying;

internal static class SearchPages
{
	private static readonly IReadOnlyDictionary<string, IReadOnlyCollection<string>> NoHighlights =
		new Dictionary<string, IReadOnlyCollection<string>>();

	public static SearchResult<TEntity> Execute<TEntity>(
		ReplicaIndex<TEntity> index,
		Query query,
		Sort sort,
		Pagination pagination,
		Func<TEntity, IReadOnlyDictionary<string, IReadOnlyCollection<string>>>? highlight)
		where TEntity : class
	{
		using var activity = index.Telemetry.ActivitySource.StartActivity("search.query");
		activity?.SetTag("search.index", index.Schema.IndexName);
		var result = index.Search(searcher =>
		{
			var from = pagination.Page * pagination.Size;
			if (pagination.Size <= 0)
			{
				var counter = new TotalHitCountCollector();
				searcher.Search(query, counter);
				return new SearchResult<TEntity>([], counter.TotalHits);
			}

			var docs = searcher.Search(query, null, from + pagination.Size, sort, false, false);
			var hits = docs.ScoreDocs
				.Skip(from)
				.Select(hit =>
				{
					var entity = index.Load(searcher, hit.Doc);
					return new SearchHit<TEntity>(entity, highlight?.Invoke(entity) ?? NoHighlights);
				})
				.ToArray();
			return new SearchResult<TEntity>(hits, docs.TotalHits);
		});

		activity?.SetTag("search.total_hits", result.Total);
		return result;
	}

	public static SearchResult<TEntity> ExecuteInIndexOrder<TEntity>(
		ReplicaIndex<TEntity> index,
		Query query,
		Pagination pagination,
		Func<IndexSearcher, long> count)
		where TEntity : class
	{
		using var activity = index.Telemetry.ActivitySource.StartActivity("search.query");
		activity?.SetTag("search.index", index.Schema.IndexName);
		activity?.SetTag("search.index_order", true);
		var result = index.Search(searcher =>
		{
			var total = count(searcher);
			if (pagination.Size <= 0) return new SearchResult<TEntity>([], total);

			var collector = new IndexOrderCollector(pagination.Page * pagination.Size, pagination.Size);
			searcher.Search(query, collector);
			var hits = collector.Docs
				.Select(doc => new SearchHit<TEntity>(index.Load(searcher, doc), NoHighlights))
				.ToArray();
			return new SearchResult<TEntity>(hits, total);
		});

		activity?.SetTag("search.total_hits", result.Total);
		return result;
	}

	public static long Count(IndexSearcher searcher, Query query)
	{
		var counter = new TotalHitCountCollector();
		searcher.Search(query, counter);
		return counter.TotalHits;
	}
}
