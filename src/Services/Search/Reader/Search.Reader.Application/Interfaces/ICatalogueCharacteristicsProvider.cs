using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Interfaces;

public interface ICatalogueCharacteristicsProvider
{
	Task<IReadOnlyList<CharacteristicFacet>> GetAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken);

	Task<IReadOnlyList<CharacteristicValueFacet>> GetValuesAsync(
		ProductSearchCriteria criteria,
		int characteristicId,
		CancellationToken cancellationToken);
}
