using GraphQL.Common.Attributes;
using GraphQL.Common.Types;
using HotChocolate;
using MarketSources.Models;

namespace Main.Api.GraphQl.Pricing.Types.Inputs;

[GraphQLName("ProductCompetitorOffersInput")]
public sealed record GqlProductCompetitorOffersInput
{
	[GraphQLName("currencyId")]
	public required int CurrencyId { get; init; }

	[GraphQLName("sources")]
	public IReadOnlyCollection<MarketSourceKey> Sources { get; init; } = [];

	[GraphQLName("pagination")]
	public required GqlPagination Pagination { get; init; }

	[GraphQLName("sortBy")]
	[SortableBy<global::Pricing.Entities.Offers.PriceOffer>]
	public IReadOnlyCollection<GqlSortBy>? SortBy { get; init; }
}
