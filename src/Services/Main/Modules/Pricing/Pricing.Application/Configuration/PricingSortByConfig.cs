using Application.Common.Querying;
using MarketSources.Models;
using Pricing.Entities.Offers;

namespace Pricing.Application.Configuration;

public static class PricingSortByConfig
{
	public static void Configure()
		=> QueryableSortBy
			.Value
			.MapDefault<ProductPriceOption, decimal>(x => x.Score, true)
			.Map<ProductPriceOption, decimal>("score", x => x.Score)
			.MapDefault<PriceOffer, decimal>(x => x.PurchasePrice)
			.Map<PriceOffer, decimal>("purchasePrice", x => x.PurchasePrice)
			.Map<PriceOffer, int>("availableQuantity", x => x.AvailableQuantity)
			.Map<PriceOffer, int?>("deliveryDays", x => x.DeliveryDays)
			.Map<PriceOffer, int?>("guaranteedDeliveryDays", x => x.GuaranteedDeliveryDays)
			.Map<PriceOffer, int>("deliveryProbability", x => x.DeliveryProbability)
			.Map<PriceOffer, MarketSourceKey>("source", x => x.Source)
			.Map<PriceOffer, DateTime>("updatedAt", x => x.UpdatedAt);
}
