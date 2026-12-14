using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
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
		if (!criteria.IsUnfiltered)
			return repository.GetCharacteristicFacets(criteria);

		return await cache.GetOrSetAsync<IReadOnlyList<CharacteristicFacet>>(
			CacheKeys.CatalogueCharacteristics.Unfiltered,
			(_, _) => Task.FromResult(repository.GetCharacteristicFacets(criteria)),
			CacheOptions,
			cancellationToken);
	}
}
