using System.Linq.Expressions;
using Domain;
using Domain.Interfaces;
using MarketSources.Models;
using MarketSources.Sources;

namespace Pricing.Entities.Offers;

public class PriceOffer : AuditableEntity<PriceOffer, Guid>, ILinqEntity<PriceOffer, Guid>
{
	private PriceOffer()
	{
	}

	public Guid Id { get; private set; }

	public int ProductId { get; private set; }

	public int CurrencyId { get; private set; }

	public string? OfferForStorage { get; private set; }

	public decimal PurchasePrice { get; private set; }

	public MarketSourceKey Source { get; private set; }

	public string SourceOfferKey { get; private set; } = string.Empty;

	public string? SourceWarehouseName { get; private set; }

	public int AvailableQuantity { get; private set; }

	public int MinimumPurchaseQuantity { get; private set; }

	public int QuantityCoefficient { get; private set; }

	public int DaysToRefund { get; private set; }

	public int? DeliveryDays { get; private set; }

	public int? GuaranteedDeliveryDays { get; private set; }

	public DateTime? OrderTill { get; private set; }

	public DateTime? SourceOccurredAt { get; private set; }

	public int DeliveryProbability { get; private set; }

	public DateTime ExpiresAt { get; private set; }

	public static Expression<Func<PriceOffer, Guid>> GetKeySelector() => x => x.Id;

	public static Expression<Func<PriceOffer, bool>> GetEqualityExpression(Guid key) => x => x.Id == key;

	public static PriceOffer CreateForSupplier(
		int productId,
		int currencyId,
		string offerForStorage,
		decimal price,
		MarketSourceKey source,
		string sourceOfferKey,
		int availableQuantity,
		int minimumPurchaseQuantity,
		int quantityCoefficient,
		int daysToRefund,
		int deliveryDays,
		int guaranteedDeliveryDays,
		int deliveryProbability,
		DateTime orderTill,
		DateTime expiresAt)
		=> new()
		{
			Id = Guid.NewGuid(),
			ProductId = productId,
			OfferForStorage = offerForStorage,
			CurrencyId = currencyId,
			PurchasePrice = price,
			Source = source,
			SourceOfferKey = sourceOfferKey,
			AvailableQuantity = availableQuantity,
			MinimumPurchaseQuantity = minimumPurchaseQuantity,
			QuantityCoefficient = quantityCoefficient,
			DaysToRefund = daysToRefund,
			DeliveryDays = deliveryDays,
			GuaranteedDeliveryDays = guaranteedDeliveryDays,
			DeliveryProbability = deliveryProbability,
			OrderTill = orderTill,
			ExpiresAt = expiresAt
		};

	public static PriceOffer CreateForOurWarehouse(
		int productId,
		int currencyId,
		string offerForStorage,
		decimal price,
		string sourceOfferKey,
		int availableQuantity,
		int minimumPurchaseQuantity,
		int quantityCoefficient,
		int daysToRefund,
		DateTime occuredAt)
		=> new()
		{
			Id = Guid.NewGuid(),
			ProductId = productId,
			OfferForStorage = offerForStorage,
			CurrencyId = currencyId,
			PurchasePrice = price,
			Source = OurWarehouseMarketSource.SourceKey,
			SourceOfferKey = sourceOfferKey,
			AvailableQuantity = availableQuantity,
			MinimumPurchaseQuantity = minimumPurchaseQuantity,
			QuantityCoefficient = quantityCoefficient,
			DaysToRefund = daysToRefund,
			DeliveryDays = null,
			GuaranteedDeliveryDays = null,
			DeliveryProbability = 99,
			OrderTill = null,
			SourceOccurredAt = occuredAt,
			ExpiresAt = DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)
		};

	public static PriceOffer CreateForCompetitor(
		int productId,
		int currencyId,
		decimal price,
		MarketSourceKey source,
		string sourceOfferKey,
		string? sourceWarehouseName,
		int availableQuantity,
		int minimumPurchaseQuantity,
		int quantityCoefficient,
		int daysToRefund,
		int? deliveryDays,
		int? guaranteedDeliveryDays,
		int deliveryProbability,
		DateTime expiresAt)
		=> new()
		{
			Id = Guid.NewGuid(),
			ProductId = productId,
			OfferForStorage = null,
			CurrencyId = currencyId,
			PurchasePrice = price,
			Source = source,
			SourceOfferKey = sourceOfferKey,
			SourceWarehouseName = sourceWarehouseName,
			AvailableQuantity = availableQuantity,
			MinimumPurchaseQuantity = minimumPurchaseQuantity,
			QuantityCoefficient = quantityCoefficient,
			DaysToRefund = daysToRefund,
			DeliveryDays = deliveryDays,
			GuaranteedDeliveryDays = guaranteedDeliveryDays,
			DeliveryProbability = deliveryProbability,
			OrderTill = null,
			ExpiresAt = expiresAt
		};

	public override Guid GetId() => Id;
}
