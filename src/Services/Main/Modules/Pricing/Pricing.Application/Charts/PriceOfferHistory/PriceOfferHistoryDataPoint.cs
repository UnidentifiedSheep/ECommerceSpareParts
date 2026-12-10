using System.Text.Json.Serialization;
using Main.Modules.Analytics.Abstractions.Interfaces.ChartData;
using Pricing.Entities;
using Pricing.Entities.Enums;
using SchemaGeneration.Abstractions.Attributes;

namespace Pricing.Application.Charts.PriceOfferHistory;

public sealed record PriceOfferHistoryDataPoint : IChartDataPoint
{
	[JsonPropertyName("periodStart")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistoryPointPeriodStartNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryPointPeriodStartDescriptionMessage.Key)]
	public required DateTime PeriodStart { get; init; }

	[JsonPropertyName("sources")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistoryPointSourcesNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryPointSourcesDescriptionMessage.Key)]
	public required IReadOnlyList<PriceOfferHistoryDataPointSource> Sources { get; init; }
}

public sealed record PriceOfferHistoryDataPointSource
{
	[JsonPropertyName("source")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistorySourceSourceNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistorySourceSourceDescriptionMessage.Key)]
	public required PriceOfferSource Source { get; init; }

	[JsonPropertyName("minPrice")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistorySourceMinPriceNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistorySourceMinPriceDescriptionMessage.Key)]
	public required decimal MinPrice { get; init; }

	[JsonPropertyName("maxPrice")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistorySourceMaxPriceNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistorySourceMaxPriceDescriptionMessage.Key)]
	public required decimal MaxPrice { get; init; }

	[JsonPropertyName("avgPrice")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistorySourceAvgPriceNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistorySourceAvgPriceDescriptionMessage.Key)]
	public required decimal AvgPrice { get; init; }

	[JsonPropertyName("offersCount")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistorySourceOffersCountNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistorySourceOffersCountDescriptionMessage.Key)]
	public required int OffersCount { get; init; }
}
