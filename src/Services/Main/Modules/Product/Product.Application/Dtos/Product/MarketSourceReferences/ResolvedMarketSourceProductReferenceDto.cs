using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Product.MarketSourceReferences;

public record ResolvedMarketSourceProductReferenceDto
{
	[JsonPropertyName("productId")]
	public required int ProductId { get; init; }

	[JsonPropertyName("source")]
	public required MarketSourceKey Source { get; init; }

	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("sourceProducerName")]
	public required string SourceProducerName { get; init; }

	[JsonPropertyName("isMapped")]
	public required bool IsMapped { get; init; }
}
