using System.Text.Json.Serialization;
using Main.Entities.Order.Enums.Orders;

namespace Main.Modules.Order.Application.Orders.Dtos;

public sealed record OrderItemDto
{
	[JsonPropertyName("id")]
	public required int Id { get; init; }

	[JsonPropertyName("orderId")]
	public required Guid OrderId { get; init; }

	[JsonPropertyName("productId")]
	public required int ProductId { get; init; }

	[JsonPropertyName("count")]
	public required int Count { get; init; }

	[JsonPropertyName("unitPrice")]
	public required decimal? UnitPrice { get; init; }

	[JsonPropertyName("discountedPrice")]
	public required decimal? DiscountedPrice { get; init; }

	[JsonPropertyName("issuedQuantity")]
	public required int IssuedQuantity { get; init; }

	[JsonPropertyName("effectivePrice")]
	public decimal? EffectivePrice => DiscountedPrice ?? UnitPrice;

	[JsonPropertyName("remainingQuantity")]
	public int RemainingQuantity => Count - IssuedQuantity;

	[JsonPropertyName("totalPrice")]
	public decimal? TotalPrice => EffectivePrice * Count;

	[JsonPropertyName("priceOrigin")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	public required PriceOrigin PriceOrigin { get; init; }
}
