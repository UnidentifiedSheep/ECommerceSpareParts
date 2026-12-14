using Application.Common.Interfaces.Cqrs;
using Application.Common.Models;
using Search.Enums;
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
		=> provider.GetAsync(
			new ProductSearchCriteria
			{
				Text = new CatalogueTextCriteria
				{
					Query = request.Query?.Trim() ?? string.Empty,
					SkuModes = request.SkuModes,
					NameModes = request.NameModes
				},
				ProducerIds = request.ProducerIds.Distinct().ToArray(),
				ProductGroupIds = request.ProductGroupIds?.Distinct().ToArray() ?? [],
				Attributes = request.ProductCriteria,
				Pagination = new Pagination(0, 0)
			},
			cancellationToken);
}
