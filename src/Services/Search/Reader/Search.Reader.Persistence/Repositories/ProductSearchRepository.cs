using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Models.Searching;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Repositories;

internal sealed class ProductSearchRepository(
	ReplicaIndex<Product> index,
	ProductIndexSchema schema,
	IEntityHighlighter<Product> highlighter) : IProductSearchRepository
{
	public Task<SearchResult<Product>> Search(CatalogueSearchCriteria criteria, CancellationToken cancellationToken = default)
	{
		var query = QueryParts.ApplyFilter(
			CatalogueTextQuery.Build(criteria, schema.NormalizedSku, schema.Name),
			ProductFilters.Build(schema, criteria));
		if (string.IsNullOrWhiteSpace(criteria.Query) && criteria.SortBy.Count == 0)
			return Task.FromResult(SearchPages.ExecuteInIndexOrder(
				index,
				query,
				criteria.Pagination,
				searcher => Count(searcher, query, criteria)));

		return Task.FromResult(SearchPages.Execute(
			index,
			new SearchRequest(
				query,
				schema.ToSort(criteria.SortBy),
				criteria.Pagination,
				CatalogueHighlightQuery.From(criteria)),
			highlighter));
	}

	private long Count(IndexSearcher searcher, Query query, CatalogueSearchCriteria criteria)
		=> ProductFilters.HasCriteria(criteria)
			? SearchPages.Count(searcher, query)
			: searcher.IndexReader.NumDocs - SearchPages.Count(searcher, ProductFilters.NotReady(schema));
}
