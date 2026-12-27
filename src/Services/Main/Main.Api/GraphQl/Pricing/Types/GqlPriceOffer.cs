using HotChocolate;
using Main.Api.GraphQl.Types;
using MarketSources.Models;
using Pricing.Application.Dtos.Price;

namespace Main.Api.GraphQl.Pricing.Types;

[GraphQLName("PriceOffer")]
public sealed record GqlPriceOffer([property: GraphQLIgnore]
	PriceOfferDto Dto)
{
	[GraphQLName("id")]
	public Guid Id => Dto.Id;

	[GraphQLIgnore]
	public int ProductId => Dto.ProductId;

	[GraphQLIgnore]
	public int CurrencyId => Dto.CurrencyId;

	[GraphQLName("offerForStorage")]
	public GqlStorage? OfferForStorage => Dto.OfferForStorage is { } code ? new GqlStorage(code) : null;

	[GraphQLName("purchasePrice")]
	public decimal PurchasePrice => Dto.PurchasePrice;

	[GraphQLIgnore]
	public MarketSourceKey SourceKey => Dto.Source;

	[GraphQLName("warehouseName")]
	public string? WarehouseName => Dto.WarehouseName;

	[GraphQLName("availableQuantity")]
	public int AvailableQuantity => Dto.AvailableQuantity;

	[GraphQLName("minimumPurchaseQuantity")]
	public int MinimumPurchaseQuantity => Dto.MinimumPurchaseQuantity;

	[GraphQLName("quantityCoefficient")]
	public int QuantityCoefficient => Dto.QuantityCoefficient;

	[GraphQLName("daysToRefund")]
	public int DaysToRefund => Dto.DaysToRefund;

	[GraphQLName("deliveryDays")]
	public int? DeliveryDays => Dto.DeliveryDays;

	[GraphQLName("guaranteedDeliveryDays")]
	public int? GuaranteedDeliveryDays => Dto.GuaranteedDeliveryDays;

	[GraphQLName("deliveryDate")]
	public DateTime? DeliveryDate => Dto.DeliveryDate;

	[GraphQLName("guaranteedDeliveryDate")]
	public DateTime? GuaranteedDeliveryDate => Dto.GuaranteedDeliveryDate;

	[GraphQLName("deliveryProbability")]
	public int DeliveryProbability => Dto.DeliveryProbability;

	[GraphQLName("orderTill")]
	public DateTime? OrderTill => Dto.OrderTill;

	[GraphQLName("updatedAt")]
	public DateTime UpdatedAt => Dto.UpdatedAt;

	[GraphQLName("expiresAt")]
	public DateTime ExpiresAt => Dto.ExpiresAt;
}
