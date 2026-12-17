using System.Text.Json.Serialization;

namespace Main.Modules.Product.Application.Dtos.Product;

public record ProductDonorLinkDto
{
	[JsonPropertyName("childProductId")]
	public required int ChildProductId { get; init; }

	[JsonPropertyName("parentProductId")]
	public required int ParentProductId { get; init; }

	[JsonPropertyName("quantity")]
	public required int Quantity { get; init; }
}
