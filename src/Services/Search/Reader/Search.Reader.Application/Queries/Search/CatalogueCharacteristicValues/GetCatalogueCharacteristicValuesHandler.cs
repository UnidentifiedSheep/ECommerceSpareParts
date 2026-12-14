using Application.Common.Interfaces.Cqrs;
using Search.Enums;
using Search.Reader.Application.Extensions;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Application.Queries.Search.CatalogueCharacteristicValues;

public sealed record GetCatalogueCharacteristicValuesQuery(
	int CharacteristicId,
	string? Query,
	IReadOnlySet<SearchMatchType> SkuModes,
	IReadOnlySet<SearchMatchType> NameModes,
	IReadOnlyCollection<int> ProducerIds,
	IReadOnlyCollection<int>? ProductGroupIds = null,
	ProductAttributeCriteria? ProductCriteria = null) : IQuery<GetCatalogueCharacteristicValuesResult>, ICatalogueProductFilter;

public sealed record GetCatalogueCharacteristicValuesResult(
	int CharacteristicId,
	string Name,
	long Total,
	IReadOnlyList<CharacteristicValueFacet> Values);

public sealed class GetCatalogueCharacteristicValuesHandler(
	ICatalogueCharacteristicsProvider provider,
	ICharacteristicNameRepository names)
	: IQueryHandler<GetCatalogueCharacteristicValuesQuery, GetCatalogueCharacteristicValuesResult>
{
	public async Task<GetCatalogueCharacteristicValuesResult> Handle(
		GetCatalogueCharacteristicValuesQuery request,
		CancellationToken cancellationToken)
	{
		var values = await provider.GetValuesAsync(
			request.ToProductSearchCriteria(),
			request.CharacteristicId,
			cancellationToken);

		return new GetCatalogueCharacteristicValuesResult(
			request.CharacteristicId,
			names.GetNames().NameOf(request.CharacteristicId),
			values.Count,
			values.Take(CatalogueSearchDefaults.MaxCharacteristicValues).ToArray());
	}
}
