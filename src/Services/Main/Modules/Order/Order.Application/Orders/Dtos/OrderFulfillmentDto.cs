using System.Text.Json.Serialization;

namespace Main.Modules.Order.Application.Orders.Dtos;

public sealed record OrderFulfillmentDto
{
	[JsonPropertyName("orderId")]
	public required Guid OrderId { get; init; }

	[JsonPropertyName("orderItemId")]
	public required int OrderItemId { get; init; }

	[JsonPropertyName("saleContentId")]
	public required int SaleContentId { get; init; }

	[JsonPropertyName("quantity")]
	public required int Quantity { get; init; }

	[JsonPropertyName("maxQuantity")]
	public required int MaxQuantity { get; init; }
}
