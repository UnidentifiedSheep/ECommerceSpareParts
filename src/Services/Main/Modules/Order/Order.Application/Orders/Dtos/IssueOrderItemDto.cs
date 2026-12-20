using System.Text.Json.Serialization;

namespace Main.Modules.Order.Application.Orders.Dtos;

public record IssueOrderItemDto
{
	[JsonPropertyName("orderItemId")]
	public required int OrderItemId { get; init; }

	[JsonPropertyName("quantity")]
	public required int Quantity { get; init; }

	[JsonPropertyName("comment")]
	public string? Comment { get; init; }
}
