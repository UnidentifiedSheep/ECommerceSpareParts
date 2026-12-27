using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Product.References;

public record ProductReferenceDto
{
	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("producerName")]
	public required string ProducerName { get; init; }

	[JsonPropertyName("source")]
	public MarketSourceKey? Source { get; init; }
}
