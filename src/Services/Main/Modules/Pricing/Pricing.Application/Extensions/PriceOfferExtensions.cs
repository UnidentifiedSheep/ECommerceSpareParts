using Pricing.Application.Dtos.Price;
using Pricing.Entities.Offers;

namespace Pricing.Application.Extensions;

public static class PriceOfferExtensions
{
	public static PriceOfferDto ToDto(
		this PriceOffer offer,
		DateTime? deliveryDate,
		DateTime? guaranteedDeliveryDate)
		=> new()
		{
			Id = offer.Id,
			ProductId = offer.ProductId,
			CurrencyId = offer.CurrencyId,
			OfferForStorage = offer.OfferForStorage,
			PurchasePrice = offer.PurchasePrice,
			Source = offer.Source,
			WarehouseName = offer.SourceWarehouseName,
			AvailableQuantity = offer.AvailableQuantity,
			MinimumPurchaseQuantity = offer.MinimumPurchaseQuantity,
			QuantityCoefficient = offer.QuantityCoefficient,
			DaysToRefund = offer.DaysToRefund,
			DeliveryDays = offer.DeliveryDays,
			GuaranteedDeliveryDays = offer.GuaranteedDeliveryDays,
			DeliveryDate = deliveryDate,
			GuaranteedDeliveryDate = guaranteedDeliveryDate,
			DeliveryProbability = offer.DeliveryProbability,
			OrderTill = offer.OrderTill,
			UpdatedAt = offer.UpdatedAt,
			ExpiresAt = offer.ExpiresAt
		};
}
