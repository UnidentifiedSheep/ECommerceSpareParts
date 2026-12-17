using HotChocolate;
using Main.Modules.Product.Application.Dtos.Product;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("ProductDonorLink")]
public record GqlProductDonorLink(
	[property: GraphQLIgnore]
	ProductDonorLinkDto LinkDto)
{
	[GraphQLName("child")]
	public GqlProduct Child => new(LinkDto.ChildProductId);

	[GraphQLName("parent")]
	public GqlProduct Parent => new(LinkDto.ParentProductId);

	[GraphQLName("quantity")]
	public int Quantity => LinkDto.Quantity;
}
