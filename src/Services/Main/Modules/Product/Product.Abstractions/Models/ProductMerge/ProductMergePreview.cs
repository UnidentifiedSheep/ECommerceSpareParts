using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions.Dtos.Product;

namespace Main.Modules.Product.Abstractions.Models.ProductMerge;

public sealed class ProductMergePreview(int sourceId, int targetId)
{
	public int SourceId { get; } = sourceId;

	public int TargetId { get; } = targetId;

	public string Sku { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int ProducerId { get; set; }

	public string? Description { get; set; }

	public string? Indicator { get; set; }

	public int? PackingUnit { get; set; }

	public int? ProductGroupId { get; set; }

	public int? PairId { get; set; }

	public List<string> Eans { get; set; } = [];

	public List<string> Images { get; set; } = [];

	public List<ProductCharacteristicDto> Characteristics { get; set; } = [];

	public ProductSizeDto? Size { get; set; }

	public ProductWeightDto? Weight { get; set; }

	public List<ILocalizableMessage> Warnings { get; } = [];
}
