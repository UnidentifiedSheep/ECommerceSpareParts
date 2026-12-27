using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Product.References;

public record ResolvedProductReferenceDto
{
	[JsonPropertyName("producerId")]
	public required int? ProducerId { get; init; }

	[JsonPropertyName("productId")]
	public required int? ProductId { get; init; }

	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("producerName")]
	public required string ProducerName { get; init; }

	[JsonPropertyName("supplier")]
	public MarketSourceKey? Supplier { get; init; }
}
