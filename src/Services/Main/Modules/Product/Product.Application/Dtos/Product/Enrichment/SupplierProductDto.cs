using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Dtos.Product.Enrichment;

public record SupplierProductDto
{
	[JsonPropertyName("id")]
	public required int Id { get; init; }

	[JsonPropertyName("sku")]
	public required string Sku { get; init; }

	[JsonPropertyName("producer")]
	public required string Producer { get; init; }

	[JsonPropertyName("supplier")]
	public required MarketSourceKey Supplier { get; init; }

	[JsonPropertyName("candidateId")]
	public Guid? CandidateId { get; init; }

	[JsonPropertyName("names")]
	public required IReadOnlyList<SupplierProductNameDto> Names { get; init; }
}
