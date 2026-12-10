using Lucene.Net.Search;
using Search.Entities;
using Search.Enums;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Models.Highlighting;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Repositories;

internal sealed class CatalogueCandidateSearchRepository(
	ReplicaIndex<CatalogueCandidate> index,
	CatalogueCandidateIndexSchema schema) : ICatalogueCandidateSearchRepository
{
	public Task<SearchResult<CatalogueCandidate>> Search(
		CatalogueSearchCriteria criteria,
		CancellationToken cancellationToken = default)
	{
		var filter = QueryParts.NewFilter();
		if (criteria.ProducerIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProducerIds.Select(schema.ProducerId.Equal)), Occur.MUST);
		if (criteria.CandidateMappingStatus == CandidateMappingStatus.Mapped)
			filter.Add(schema.MappedProductId.Exists(), Occur.MUST);
		else if (criteria.CandidateMappingStatus == CandidateMappingStatus.Unmapped)
			filter.Add(schema.MappedProductId.Exists(), Occur.MUST_NOT);

		var query = QueryParts.ApplyFilter(
			CatalogueTextQuery.Build(criteria, schema.NormalizedSku, schema.Names),
			filter);
		return Task.FromResult(SearchPages.Execute(
			index,
			query,
			schema.ToSort(criteria.SortBy),
			criteria.Pagination,
			Highlighter(criteria)));
	}

	private Func<CatalogueCandidate, IReadOnlyDictionary<string, IReadOnlyCollection<string>>>? Highlighter(
		CatalogueSearchCriteria criteria)
	{
		if (!criteria.IncludeHighlights || string.IsNullOrWhiteSpace(criteria.Query)) return null;
		var query = HighlightQuery.Create(criteria.Query, criteria.SkuModes, criteria.NameModes, schema.Names);
		return candidate =>
		{
			var highlights = new Dictionary<string, IReadOnlyCollection<string>>();
			if (CatalogueHighlighter.Sku(candidate.Sku, query) is { } sku)
				highlights["sku"] = [sku];
			var names = candidate.Names
				.Select(name => CatalogueHighlighter.Text(schema.Names, name, query))
				.OfType<string>()
				.ToArray();
			if (names.Length > 0)
				highlights["names"] = names;
			return highlights;
		};
	}
}
