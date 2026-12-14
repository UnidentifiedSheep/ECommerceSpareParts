using Lucene.Net.Search;
using Search.Entities;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Execution;

internal static class CharacteristicFacets
{
	public static IReadOnlyList<CharacteristicFacet> Execute(
		ReplicaIndex<Product> index,
		Query query,
		string summaryField)
	{
		using var activity = index.Telemetry.ActivitySource.StartActivity("search.characteristic_facets");
		activity?.SetTag("search.index", index.Schema.IndexName);
		var visible = QueryParts.ExcludeHidden(query, index.Schema.Hidden);
		var result = index.Search(searcher => Collect(searcher, visible, summaryField));
		activity?.SetTag("search.total_hits", result.Hits);
		return result.ToFacets();
	}

	private static CharacteristicFacetCollector Collect(IndexSearcher searcher, Query query, string summaryField)
	{
		var collector = new CharacteristicFacetCollector(summaryField);
		searcher.Search(query, collector);
		return collector;
	}
}
