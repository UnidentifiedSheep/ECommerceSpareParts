using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Producer.SourceMappings;

public record ProducerSourceMappingDto
{
	[JsonPropertyName("id")]
	public required int Id { get; init; }

	[JsonPropertyName("producerId")]
	public required int ProducerId { get; init; }

	[JsonPropertyName("source")]
	public required MarketSourceKey Source { get; init; }

	[JsonPropertyName("sourceProducerName")]
	public required string SourceProducerName { get; init; }
}
