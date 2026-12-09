using Main.Modules.Product.Abstractions.Models.ProductMerge;
namespace Main.Modules.Product.Application.Models.ProductMerge;

public sealed record ProductMergePreviewResult(
	ProductMergePreview Product,
	IReadOnlyList<ProductMergeWarning> Warnings,
	IReadOnlyList<ProductMergeAffectedRows> AffectedRows);
