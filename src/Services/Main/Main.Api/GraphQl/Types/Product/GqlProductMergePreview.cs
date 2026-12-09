using HotChocolate;
using Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductMergePreview")]
public sealed class GqlProductMergePreview(ProductMergePreviewResult result)
{
	[GraphQLName("product")]
	public GqlProductMergeResult Product { get; } = new(result.Product);

	[GraphQLName("warnings")]
	public IReadOnlyList<GqlProductMergeWarning> Warnings { get; }
		= result.Warnings.Select(warning => new GqlProductMergeWarning(warning)).ToList();

	[GraphQLName("affectedRows")]
	public IReadOnlyList<GqlProductMergeAffectedRows> AffectedRows { get; }
		= result.AffectedRows.Select(rows => new GqlProductMergeAffectedRows(rows)).ToList();
}
