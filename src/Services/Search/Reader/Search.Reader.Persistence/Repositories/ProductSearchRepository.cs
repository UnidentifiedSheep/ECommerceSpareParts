using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Models.Highlighting;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Repositories;

internal sealed class ProductSearchRepository(ReplicaIndex<Product> index, ProductIndexSchema schema)
	: IProductSearchRepository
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
			query,
			schema.ToSort(criteria.SortBy),
			criteria.Pagination,
			Highlighter(criteria)));
	}

	private long Count(IndexSearcher searcher, Query query, CatalogueSearchCriteria criteria)
		=> ProductFilters.HasCriteria(criteria)
			? SearchPages.Count(searcher, query)
			: searcher.IndexReader.NumDocs - SearchPages.Count(searcher, ProductFilters.NotReady(schema));

	private Func<Product, IReadOnlyDictionary<string, IReadOnlyCollection<string>>>? Highlighter(
		CatalogueSearchCriteria criteria)
	{
		if (!criteria.IncludeHighlights || string.IsNullOrWhiteSpace(criteria.Query)) return null;
		var query = HighlightQuery.Create(criteria.Query, criteria.SkuModes, criteria.NameModes, schema.Name);
		return product =>
		{
			var highlights = new Dictionary<string, IReadOnlyCollection<string>>();
			if (CatalogueHighlighter.Sku(product.Sku, query) is { } sku)
				highlights["sku"] = [sku];
			if (CatalogueHighlighter.Text(schema.Name, product.Name, query) is { } name)
				highlights["name"] = [name];
			return highlights;
		};
	}
}
