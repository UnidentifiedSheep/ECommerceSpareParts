using HotChocolate;
using Main.Modules.Product.Application.Dtos.Product;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductLink")]
public record GqlProductLink(
	[property: GraphQLIgnore]
	ProductLinkDto LinkDto)
{
	[GraphQLName("quantity")]
	public int Quantity => LinkDto.Quantity;

	[GraphQLName("product")]
	public GqlProduct Product => new(LinkDto.Product);
}
