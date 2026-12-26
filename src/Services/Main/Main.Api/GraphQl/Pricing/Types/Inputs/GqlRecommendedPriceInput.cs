using HotChocolate;
using MarketSources.Models;

namespace Main.Api.GraphQl.Pricing.Types.Inputs;

[GraphQLName("RecommendedPriceInput")]
public sealed record GqlRecommendedPriceInput
{
	[GraphQLName("currencyId")]
	public required int CurrencyId { get; init; }

	[GraphQLName("storageCode")]
	public required string StorageCode { get; init; }

	[GraphQLName("quantity")]
	public required int Quantity { get; init; }

	[GraphQLName("sources")]
	public IReadOnlyCollection<MarketSourceKey> Sources { get; init; } = [];
}
