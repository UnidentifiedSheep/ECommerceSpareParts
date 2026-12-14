using Search.Entities;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Catalogue;
using Search.Reader.Persistence.Execution;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;

namespace Search.Reader.Persistence.Repositories;

internal sealed class ProductSearchRepository(
	ReplicaIndex<Product> index,
	ProductSearchRequestBuilder builder,
	IEntityHighlighter<Product> highlighter,
	ProductIndexSchema schema) : IProductSearchRepository
{
	public SearchResult<Product> Search(ProductSearchCriteria criteria)
		=> SearchPages.Execute(index, builder.Build(criteria), highlighter);

	public IReadOnlyList<CharacteristicFacet> GetCharacteristicFacets(ProductSearchCriteria criteria)
		=> CharacteristicFacets.Execute(index, builder.BuildQuery(criteria), schema.Characteristics.SummaryName);

	public IReadOnlyList<CharacteristicValueFacet> GetCharacteristicValues(ProductSearchCriteria criteria, int characteristicId)
		=> CharacteristicValueFacets.Execute(index, schema, builder.BuildQuery(criteria), characteristicId);
}
