using System.Text.Json.Serialization;

namespace Main.Modules.Order.Application.Orders.Dtos;

public record IssueOrderDto
{
	[JsonPropertyName("orderId")]
	public required Guid OrderId { get; init; }

	[JsonPropertyName("rowVersion")]
	public required uint RowVersion { get; init; }

	[JsonPropertyName("items")]
	public required IReadOnlyCollection<IssueOrderItemDto> Items { get; init; }
}
