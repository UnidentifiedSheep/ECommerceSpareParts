using Contracts.Products;
using Extensions;
using Search.Entities;
using Search.Enums;

namespace Search.Writer.Application.Models.ProductUpdates;

public sealed record ProductCoreUpdate : ProductFieldUpdate
{
	public string? Sku { get; init; }

	public string? NormalizedSku { get; init; }

	public string? Name { get; init; }

	public int ProducerId { get; init; }

	public int? ProductGroupId { get; init; }

	public string? Indicator { get; init; }

	public ProductReadinessStatus ReadinessStatus { get; init; }

	public static ProductCoreUpdate From(ProductSnapshot product, DateTime updatedAt)
		=> new()
		{
			ProductId = product.Id,
			UpdatedAt = updatedAt,
			Sku = product.Sku,
			NormalizedSku = product.Sku?.OnlyCharacterToLower(),
			Name = product.Name,
			ProducerId = product.ProducerId,
			ProductGroupId = product.ProductGroupId,
			Indicator = product.Indicator,
			ReadinessStatus = product.IsDeleted ? ProductReadinessStatus.Deleted : ProductReadinessStatus.Ready
		};

	public override DateTime? GetUpdatedAt(Product product) => product.ProductUpdatedAt;

	public override Product ApplyTo(Product product)
		=> product with
		{
			Sku = Sku ?? string.Empty,
			NormalizedSku = NormalizedSku ?? string.Empty,
			Name = Name ?? string.Empty,
			ProducerId = ProducerId,
			ProductGroupId = ProductGroupId,
			Indicator = Indicator,
			ReadinessStatus = ReadinessStatus,
			ProductUpdatedAt = UpdatedAt
		};
}
