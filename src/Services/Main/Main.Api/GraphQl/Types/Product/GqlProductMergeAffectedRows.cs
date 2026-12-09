using HotChocolate;
using Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductMergeAffectedRows")]
public sealed class GqlProductMergeAffectedRows(ProductMergeAffectedRows rows)
{
	[GraphQLName("participant")]
	public string Participant => rows.Participant;

	[GraphQLName("label")]
	public string Label => rows.Label;

	[GraphQLName("count")]
	public int Count => rows.Count;
}
