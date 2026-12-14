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
	ProductAttributeCriteria? ProductCriteria = null) : IQuery<IReadOnlyList<CharacteristicFacet>>, ICatalogueProductFilter;

public sealed class GetCatalogueCharacteristicsHandler(ICatalogueCharacteristicsProvider provider)
	: IQueryHandler<GetCatalogueCharacteristicsQuery, IReadOnlyList<CharacteristicFacet>>
{
	public Task<IReadOnlyList<CharacteristicFacet>> Handle(
		GetCatalogueCharacteristicsQuery request,
		CancellationToken cancellationToken)
		=> provider.GetAsync(request.ToProductSearchCriteria(), cancellationToken);
}
