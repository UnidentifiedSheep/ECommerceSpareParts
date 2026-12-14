using Application.Common.Interfaces.Cqrs;
using Search.Enums;
using Search.Reader.Application.Extensions;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Application.Queries.Search.CatalogueCharacteristics;

public sealed record GetCatalogueCharacteristicsQuery(
	string? Query,
	IReadOnlySet<SearchMatchType> SkuModes,
	IReadOnlySet<SearchMatchType> NameModes,
	IReadOnlyCollection<int> ProducerIds,
	IReadOnlyCollection<int>? ProductGroupIds = null,
	ProductAttributeCriteria? ProductCriteria = null) : IQuery<GetCatalogueCharacteristicsResult>, ICatalogueProductFilter;

public sealed record GetCatalogueCharacteristicsResult(IReadOnlyList<CatalogueCharacteristic> Characteristics);

public sealed record CatalogueCharacteristic(
	int CharacteristicId,
	string Name,
	long ProductCount,
	CharacteristicNumericRange? Numeric);

public sealed class GetCatalogueCharacteristicsHandler(
	ICatalogueCharacteristicsProvider provider,
	ICharacteristicNameRepository names)
	: IQueryHandler<GetCatalogueCharacteristicsQuery, GetCatalogueCharacteristicsResult>
{
	public async Task<GetCatalogueCharacteristicsResult> Handle(
		GetCatalogueCharacteristicsQuery request,
		CancellationToken cancellationToken)
	{
		var facets = await provider.GetAsync(request.ToProductSearchCriteria(), cancellationToken);
		var characteristicNames = names.GetNames();
		return new GetCatalogueCharacteristicsResult(facets
			.Select(facet => new CatalogueCharacteristic(
				facet.CharacteristicId,
				characteristicNames.NameOf(facet.CharacteristicId),
				facet.ProductCount,
				facet.Numeric))
			.ToArray());
	}
}
