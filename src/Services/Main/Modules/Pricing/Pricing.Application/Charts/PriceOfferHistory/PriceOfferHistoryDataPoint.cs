using System.Text.Json.Serialization;
using Main.Modules.Analytics.Abstractions.Interfaces.ChartData;
using Pricing.Entities;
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
