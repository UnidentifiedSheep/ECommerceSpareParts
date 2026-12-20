using System.Text.Json.Serialization;

namespace Main.Modules.Sale.Application.Dtos.Sale;

public record SaleContentDto
{
	[JsonPropertyName("id")]
	public required int Id { get; init; }

	[JsonPropertyName("saleId")]
	public required Guid SaleId { get; init; }

	[JsonPropertyName("count")]
	public required int Count { get; set; }

	[JsonPropertyName("discountedPrice")]
	public required decimal DiscountedPrice { get; init; }

	[JsonPropertyName("totalSum")]
	public required decimal TotalSum { get; init; }

	[JsonPropertyName("comment")]
	public string? Comment { get; init; }

	[JsonPropertyName("originalPrice")]
	public required decimal OriginalPrice { get; init; }

	[JsonPropertyName("productId")]
	public required int ProductId { get; init; }
}
