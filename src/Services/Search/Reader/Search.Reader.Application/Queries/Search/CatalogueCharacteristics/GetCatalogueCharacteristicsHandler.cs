using Search.Entities;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Search.Enums;
using Search.Reader.Application.Dtos.Characteristics;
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
	CharacteristicDto Characteristic,
	long ProductCount,
	CharacteristicNumericRange? Numeric);

public sealed class GetCatalogueCharacteristicsHandler(
	ICatalogueCharacteristicsProvider provider,
	ICharacteristicRepository characteristics,
	IProjectionProvider<Characteristic, CharacteristicDto> projection)
	: IQueryHandler<GetCatalogueCharacteristicsQuery, GetCatalogueCharacteristicsResult>
{
	public async Task<GetCatalogueCharacteristicsResult> Handle(
		GetCatalogueCharacteristicsQuery request,
		CancellationToken cancellationToken)
	{
		var facets = await provider.GetAsync(request.ToProductSearchCriteria(), cancellationToken);
		var all = characteristics.GetAll();
		return new GetCatalogueCharacteristicsResult(facets
			.Select(facet => new CatalogueCharacteristic(
				projection.ProjectionFunc(all.Get(facet.CharacteristicId)),
				facet.ProductCount,
				facet.Numeric))
			.ToArray());
	}
}
