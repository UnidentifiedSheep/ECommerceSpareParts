using Application.Common.Interfaces.Cache;
using Application.Common.Interfaces.Settings;
using MarketSources.Models;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Static;
using Pricing.Entities.Settings;

namespace Pricing.Application.Services;

public class OfferRequestMarkerService(ISettingsService settingsService, ICache cache)
	: IOfferRequestMarkerService
{
	public async Task<bool> HasAnyMarkerAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode,
		CancellationToken token)
		=> (await GetMarkedSourcesAsync(
			[source],
			productId,
			storageCode,
			token)).Contains(source);

	public async Task<IReadOnlySet<MarketSourceKey>> GetMarkedSourcesAsync(
		IReadOnlyCollection<MarketSourceKey> sources,
		int productId,
		string? storageCode,
		CancellationToken token)
	{
		if (sources.Count == 0)
			return new HashSet<MarketSourceKey>();

		var keys = sources
			.Distinct()
			.ToDictionary(
				x => x,
				x => new[]
				{
					CacheKeys.Offer.Failed.Key(
						x,
						productId,
						storageCode),
					CacheKeys.Offer.Ok.Key(
						x,
						productId,
						storageCode)
				});
		var exists = await cache.KeyExistsAsync(keys.Values.SelectMany(x => x), token);

		return keys
			.Where(x => x.Value.Any(key => exists[key]))
			.Select(x => x.Key)
			.ToHashSet();
	}

	public async Task MarkAsOkAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode,
		CancellationToken token)
		=> await cache.SetAsync(
			CacheKeys.Offer.Ok.Key(
				source,
				productId,
				storageCode),
			true,
			CacheKeys.Offer.Ok.Ttl(
				(await settingsService.GetOrDefault<PricingSetting>(token)).Data,
				storageCode));

	public async Task MarkAsOkAsync(
		IEnumerable<int> productId,
		MarketSourceKey source,
		string? storageCode,
		CancellationToken token)
	{
		var keys = productId
			.Select(x => (CacheKeys.Offer.Ok.Key(
				source,
				x,
				storageCode), true))
			.ToArray();

		if (keys.Length == 0)
			return;

		await cache.SetAsync(
			keys,
			CacheKeys.Offer.Ok.Ttl(
				(await settingsService.GetOrDefault<PricingSetting>(token)).Data,
				storageCode));
	}

	public async Task MarkAsFailedAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode)
		=> await cache.SetAsync(
			CacheKeys.Offer.Failed.Key(
				source,
				productId,
				storageCode),
			true,
			CacheKeys.Offer.Failed.Ttl);
}
