using Lucene.Net.Search;
using Search.Enums;
using Search.Index.Schemas;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Models.Searching;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Catalogue;

internal sealed class CatalogueCandidateSearchRequestBuilder(CatalogueCandidateIndexSchema schema)
{
	public SearchRequest Build(CatalogueCandidateSearchCriteria criteria)
		=> new(
			QueryParts.ApplyFilter(
				CatalogueTextQuery.Build(criteria.Text, schema.NormalizedSku, schema.Names),
				Filter(criteria)),
			schema.ToSort(criteria.SortBy),
			criteria.Pagination,
			CatalogueHighlightQuery.From(criteria.Text));

	private BooleanQuery? Filter(CatalogueCandidateSearchCriteria criteria)
	{
		var filter = QueryParts.NewFilter();
		if (criteria.ProducerIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProducerIds.Select(schema.ProducerId.Equal)), Occur.MUST);
		if (criteria.MappingStatus == CandidateMappingStatus.Mapped)
			filter.Add(schema.MappedProductId.Exists(), Occur.MUST);
		else if (criteria.MappingStatus == CandidateMappingStatus.Unmapped)
			filter.Add(schema.MappedProductId.Exists(), Occur.MUST_NOT);
		return QueryParts.NonEmpty(filter);
	}
}
