using System.Text.Json.Serialization;

namespace Main.Modules.Product.Application.Dtos.Product;

public record ProductLinkDto
{
	[JsonPropertyName("quantity")]
	public required int Quantity { get; init; }

	[JsonPropertyName("product")]
	public required ProductDto Product { get; init; }
}
