using Enums.Time;
using GraphQL.Common.Types;
using HotChocolate;
using MarketSources.Enums;
using MarketSources.Models;

namespace Main.Api.GraphQl.Pricing.Types.Inputs;

[GraphQLName("PriceOfferHistoryInput")]
public sealed record GqlPriceOfferHistoryInput
{
	[GraphQLName("granularity")]
	public required TimeGranularity Granularity { get; init; }

	[GraphQLName("cursor")]
	public required GqlCursor<DateTime?> Cursor { get; init; }

	[GraphQLName("descending")]
	public bool Descending { get; init; } = true;

	[GraphQLName("startDate")]
	public DateTime? StartDate { get; init; }

	[GraphQLName("endDate")]
	public DateTime? EndDate { get; init; }

	[GraphQLName("currencyId")]
	public int? CurrencyId { get; init; }

	[GraphQLName("source")]
	public MarketSourceKey? Source { get; init; }

	[GraphQLName("roles")]
	public IReadOnlyCollection<MarketSourceRoles>? Roles { get; init; }

	[GraphQLName("storageCode")]
	public string? StorageCode { get; init; }
}
