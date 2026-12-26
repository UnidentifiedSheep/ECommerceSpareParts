using System.Text.Json.Serialization;
using Domain.Validation;
using Enums.Time;
using Main.Modules.Analytics.Abstractions.Charts;
using MarketSources.Enums;
using MarketSources.Models;
using Pricing.Entities;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Pricing.Application.Charts.PriceOfferHistory;

public sealed record PriceOfferHistoryChartQuery : CursorChartQueryInput<DateTime>
{
	[JsonPropertyName("productId")]
	[RequiredSchemaField]
	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.Product, "id")]
	[SchemaFieldLabel(PriceOfferHistoryQueryProductIdNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryProductIdDescriptionMessage.Key)]
	public required int ProductId { get; init; }

	[JsonPropertyName("granularity")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	[RequiredSchemaField]
	[SchemaInputControl(InputControlType.EnumSelector)]
	[SchemaDependsOnEntity(SchemaEntity.TimeGranularity)]
	[SchemaFieldLabel(PriceOfferHistoryQueryGranularityNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryGranularityDescriptionMessage.Key)]
	public TimeGranularity Granularity { get; init; } = TimeGranularity.Day;

	[JsonPropertyName("descending")]
	[RequiredSchemaField]
	[SchemaFieldLabel(PriceOfferHistoryQueryDescendingNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryDescendingDescriptionMessage.Key)]
	public bool Descending { get; init; } = true;

	[JsonPropertyName("startDate")]
	[SchemaInputControl(InputControlType.DatePicker)]
	[SchemaFieldLabel(PriceOfferHistoryQueryStartDateNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryStartDateDescriptionMessage.Key)]
	public DateTime? StartDate { get; init; }

	[JsonPropertyName("endDate")]
	[SchemaInputControl(InputControlType.DatePicker)]
	[SchemaFieldLabel(PriceOfferHistoryQueryEndDateNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryEndDateDescriptionMessage.Key)]
	public DateTime? EndDate { get; init; }

	[JsonPropertyName("currencyId")]
	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.Currency, "id")]
	[SchemaFieldLabel(PriceOfferHistoryQueryCurrencyIdNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryCurrencyIdDescriptionMessage.Key)]
	public int? CurrencyId { get; init; }

	[JsonPropertyName("source")]
	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.MarketSource, "key")]
	[SchemaFieldLabel(PriceOfferHistoryQuerySourceNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQuerySourceDescriptionMessage.Key)]
	public MarketSourceKey? Source { get; init; }

	[JsonPropertyName("roles")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	[SchemaInputControl(InputControlType.EnumSelector)]
	[SchemaDependsOnEntity(SchemaEntity.MarketSourceRole)]
	[SchemaFieldLabel(PriceOfferHistoryQueryRolesNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryRolesDescriptionMessage.Key)]
	public MarketSourceRoles Roles { get; init; } = MarketSourceRoles.None;

	[JsonPropertyName("storageCode")]
	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.Storage, "code")]
	[SchemaFieldLabel(PriceOfferHistoryQueryStorageCodeNameMessage.Key)]
	[SchemaFieldDescription(PriceOfferHistoryQueryStorageCodeDescriptionMessage.Key)]
	public string? StorageCode { get; init; }

	public void Validate()
	{
		ProductId.EnsureGreaterThan(0, PriceOfferHistoryProductIdInvalidMessage.Instance);
		Granularity.Ensure(Enum.IsDefined, PriceOfferHistoryGranularityUnsupportedMessage.Instance);
		Cursor?.Ensure(IsUtc, PriceOfferHistoryCursorInvalidMessage.Instance);
		StartDate?.Ensure(IsUtc, PriceOfferHistoryStartDateMustBeUtcMessage.Instance);
		EndDate?.Ensure(IsUtc, PriceOfferHistoryEndDateMustBeUtcMessage.Instance);
		if (StartDate is { } start && EndDate is { } end)
			start.EnsureAtMost(end, PriceOfferHistoryStartDateMustBeBeforeOrEqualEndDateMessage.Instance);
		ValidateCursor();
	}

	private static bool IsUtc(DateTime value) => value.Kind == DateTimeKind.Utc;
}
