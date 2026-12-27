using System.Text.Json.Serialization;

namespace Main.Modules.Product.Application.Dtos.Product.SupplierReferences;

public record ResolvedSupplierProductReferenceDto
{
	[JsonPropertyName("productId")]
	public required int ProductId { get; init; }

	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("supplierProducerName")]
	public required string SupplierProducerName { get; init; }

	[JsonPropertyName("isMapped")]
	public required bool IsMapped { get; init; }
}
