using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Static;
using ZiggyCreatures.Caching.Fusion;

namespace Search.Reader.Application.Services;

public sealed class CatalogueCharacteristicsProvider(
	IProductSearchRepository repository,
	IFusionCache cache) : ICatalogueCharacteristicsProvider
{
	private static readonly FusionCacheEntryOptions CacheOptions = new(CacheKeys.CatalogueCharacteristics.Ttl)
	{
		EagerRefreshThreshold = 0.9f,
		IsFailSafeEnabled = true
	};

	public async Task<IReadOnlyList<CharacteristicFacet>> GetAsync(
		ProductSearchCriteria criteria,
		CancellationToken cancellationToken)
	{
		var facets = await CountAsync(criteria, cancellationToken);
		var selected = criteria.Attributes?.Characteristics.Where(item => item.Exists != false).ToArray() ?? [];
		if (selected.Length == 0)
			return facets;

		var byId = facets.ToDictionary(facet => facet.CharacteristicId);
		foreach (var characteristic in selected)
		{
			var own = (await CountAsync(Without(criteria, characteristic.CharacteristicId), cancellationToken))
				.FirstOrDefault(facet => facet.CharacteristicId == characteristic.CharacteristicId);
			if (own is null)
				byId.Remove(characteristic.CharacteristicId);
			else
				byId[characteristic.CharacteristicId] = own;
		}

		return byId.Values
			.OrderByDescending(facet => facet.ProductCount)
			.ThenBy(facet => facet.CharacteristicId)
			.ToArray();
	}

	public async Task<IReadOnlyList<CharacteristicValueFacet>> GetValuesAsync(
		ProductSearchCriteria criteria,
		int characteristicId,
		CancellationToken cancellationToken)
	{
		var withoutOwnFilter = Without(criteria, characteristicId);
		return withoutOwnFilter.IsUnfiltered
			? await cache.GetOrSetAsync<IReadOnlyList<CharacteristicValueFacet>>(
				CacheKeys.CatalogueCharacteristics.UnfilteredValues(characteristicId),
				(_, _) => Task.FromResult(repository.GetCharacteristicValues(withoutOwnFilter, characteristicId)),
				CacheOptions,
				cancellationToken)
			: repository.GetCharacteristicValues(withoutOwnFilter, characteristicId);
	}

	private async Task<IReadOnlyList<CharacteristicFacet>> CountAsync(
		ProductSearchCriteria criteria,
		CancellationToken cancellationToken)
	{
		if (!criteria.IsUnfiltered)
			return repository.GetCharacteristicFacets(criteria);

		return await cache.GetOrSetAsync<IReadOnlyList<CharacteristicFacet>>(
			CacheKeys.CatalogueCharacteristics.Unfiltered,
			(_, _) => Task.FromResult(repository.GetCharacteristicFacets(criteria)),
			CacheOptions,
			cancellationToken);
	}

	private static ProductSearchCriteria Without(ProductSearchCriteria criteria, int characteristicId)
	{
		if (criteria.Attributes is not { } attributes ||
			attributes.Characteristics.All(item => item.CharacteristicId != characteristicId))
			return criteria;

		return criteria with
		{
			Attributes = attributes with
			{
				Characteristics = attributes.Characteristics
					.Where(item => item.CharacteristicId != characteristicId)
					.ToArray()
			}
		};
	}
}
