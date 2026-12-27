using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Producer.SupplierMappings;

public record ProducerSupplierMappingDto
{
	[JsonPropertyName("id")]
	public required int Id { get; init; }

	[JsonPropertyName("producerId")]
	public required int ProducerId { get; init; }

	[JsonPropertyName("supplier")]
	public required MarketSourceKey Supplier { get; init; }

	[JsonPropertyName("supplierProducerName")]
	public required string SupplierProducerName { get; init; }
}
