using MarketSources.Sources;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models.Pricing.PriceCandidates;
using Pricing.Entities.Offers;

namespace Pricing.Application.Services.Pricing;

public sealed class PriceCandidateBuilder : IPriceCandidateBuilder
{
	public async Task<IReadOnlyCollection<PriceCandidate>> Build(
		IReadOnlyCollection<PriceOffer> offers,
		string targetStorageCode,
		CancellationToken cancellationToken = default)
	{
		var result = new List<PriceCandidate>();

		foreach (var offer in offers)
		{
			if (offer.AvailableQuantity <= 0)
				continue;
			result.Add(
				new PriceCandidate(
					offer.Id,
					offer.ProductId,
					targetStorageCode,
					offer.Source,
					offer.PurchasePrice,
					offer.CurrencyId,
					offer.AvailableQuantity,
					offer.DeliveryDays ?? 0,
					offer.GuaranteedDeliveryDays ?? 0,
					offer.Source == OurWarehouseMarketSource.SourceKey ? 100 : offer.DeliveryProbability));
		}

		return result;
	}
}
