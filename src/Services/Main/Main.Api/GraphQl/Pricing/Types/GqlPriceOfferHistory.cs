using System.Globalization;
using HotChocolate;
using Main.Modules.Analytics.Abstractions.Charts;
using Pricing.Application.Charts.PriceOfferHistory;
using Pricing.Entities.Enums;

namespace Main.Api.GraphQl.Pricing.Types;

[GraphQLName("PriceOfferHistory")]
public sealed record GqlPriceOfferHistory([property: GraphQLIgnore]
	ChartDataResult<PriceOfferHistoryDataPoint> Result)
{
	[GraphQLName("points")]
	public IReadOnlyList<GqlPriceOfferHistoryPoint> Points
		=> Result.DataPoints.Select(point => new GqlPriceOfferHistoryPoint(point)).ToArray();

	[GraphQLName("nextCursor")]
	public DateTime? NextCursor
		=> Result.NextCursor is { } cursor
			? DateTime.Parse(cursor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
			: null;
}

[GraphQLName("PriceOfferHistoryPoint")]
public sealed record GqlPriceOfferHistoryPoint([property: GraphQLIgnore]
	PriceOfferHistoryDataPoint Point)
{
	[GraphQLName("periodStart")]
	public DateTime PeriodStart => Point.PeriodStart;

	[GraphQLName("sources")]
	public IReadOnlyList<GqlPriceOfferHistorySource> Sources
		=> Point.Sources.Select(source => new GqlPriceOfferHistorySource(source)).ToArray();
}

[GraphQLName("PriceOfferHistorySource")]
public sealed record GqlPriceOfferHistorySource([property: GraphQLIgnore]
	PriceOfferHistoryDataPointSource Price)
{
	[GraphQLName("source")]
	public PriceOfferSource Source => Price.Source;

	[GraphQLName("minPrice")]
	public decimal MinPrice => Price.MinPrice;

	[GraphQLName("maxPrice")]
	public decimal MaxPrice => Price.MaxPrice;

	[GraphQLName("avgPrice")]
	public decimal AvgPrice => Price.AvgPrice;

	[GraphQLName("offersCount")]
	public int OffersCount => Price.OffersCount;
}
