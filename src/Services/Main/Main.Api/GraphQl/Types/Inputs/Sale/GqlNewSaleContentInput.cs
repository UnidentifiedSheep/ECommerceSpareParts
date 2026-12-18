using HotChocolate;
using Main.Modules.Sale.Abstractions.Models;
using Main.Modules.Sale.Application.Dtos.Sale;

namespace Main.Api.GraphQl.Types.Inputs.Sale;

[GraphQLName("NewSaleContentInput")]
public sealed record GqlNewSaleContentInput
{
	[GraphQLName("productId")]
	public required int ProductId { get; init; }

	[GraphQLName("count")]
	public required int Count { get; init; }

	[GraphQLName("price")]
	public required decimal Price { get; init; }

	[GraphQLName("priceWithDiscount")]
	public required decimal PriceWithDiscount { get; init; }

	[GraphQLName("comment")]
	public string? Comment { get; init; }

	[GraphQLIgnore]
	public NewSaleContentDto ToDto()
		=> new()
		{
			ProductId = ProductId,
			Count = Count,
			OriginalPrice = Price,
			DiscountedPrice = PriceWithDiscount,
			Comment = Comment
		};
}
