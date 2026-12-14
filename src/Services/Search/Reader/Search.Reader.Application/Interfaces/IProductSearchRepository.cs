using Search.Entities;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Interfaces;

public interface IProductSearchRepository
{
	SearchResult<Product> Search(ProductSearchCriteria criteria);

	IReadOnlyList<CharacteristicFacet> GetCharacteristicFacets(ProductSearchCriteria criteria);

	IReadOnlyList<CharacteristicValueFacet> GetCharacteristicValues(ProductSearchCriteria criteria, int characteristicId);
}
