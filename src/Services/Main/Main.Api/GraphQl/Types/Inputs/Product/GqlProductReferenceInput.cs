using HotChocolate;
using MarketSources.Models;

namespace Main.Api.GraphQl.Types.Inputs.Product;

[GraphQLName("ProductReferenceInput")]
public sealed record GqlProductReferenceInput
{
	[GraphQLName("sku")]
	public required string Sku { get; init; }

	[GraphQLName("producerName")]
	public required string ProducerName { get; init; }

	[GraphQLName("supplier")]
	public MarketSourceKey? Supplier { get; init; }
}
