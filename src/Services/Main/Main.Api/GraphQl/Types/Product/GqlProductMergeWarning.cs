using HotChocolate;
using Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductMergeWarning")]
public sealed class GqlProductMergeWarning(ProductMergeWarning warning)
{
	[GraphQLName("key")]
	public string Key => warning.Key;

	[GraphQLName("message")]
	public string Message => warning.Message;
}
