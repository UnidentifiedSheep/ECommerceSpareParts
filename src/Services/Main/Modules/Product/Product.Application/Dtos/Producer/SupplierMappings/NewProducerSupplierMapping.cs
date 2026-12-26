using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Producer.SupplierMappings;

public record NewProducerSupplierMapping
{
	[JsonPropertyName("producerId")]
	public required int ProducerId { get; init; }

	[JsonPropertyName("supplier")]
	public required MarketSourceKey Supplier { get; init; }

	[JsonPropertyName("supplierProducerName")]
	public required string SupplierProducerName { get; init; }
}
