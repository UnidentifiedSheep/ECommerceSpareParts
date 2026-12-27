using System.Text.Json.Serialization;
using Main.Entities;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Modules.MarketSources.Application.NamedObjects.MarketSource.TruckDrive;

public record TruckDriveCompetitorSettingInputData
{
	[JsonPropertyName("isEnabled")]
	[RequiredSchemaField]
	[SchemaFieldLabel(CompetitorTruckDriveSettingIsEnabledNameMessage.Key)]
	[SchemaFieldDescription(CompetitorTruckDriveSettingIsEnabledDescriptionMessage.Key)]
	public bool IsEnabled { get; init; }

	[JsonPropertyName("baseUrl")]
	[SchemaInputControl(InputControlType.TextField)]
	[SchemaFieldLabel(CompetitorTruckDriveSettingBaseUrlNameMessage.Key)]
	[SchemaFieldDescription(CompetitorTruckDriveSettingBaseUrlDescriptionMessage.Key)]
	public string? BaseUrl { get; init; }
}

public record TruckDriveCompetitorSettingOutputData
{
	[JsonPropertyName("isEnabled")]
	[RequiredSchemaField]
	[SchemaFieldLabel(CompetitorTruckDriveSettingIsEnabledNameMessage.Key)]
	[SchemaFieldDescription(CompetitorTruckDriveSettingIsEnabledDescriptionMessage.Key)]
	public bool IsEnabled { get; init; }

	[JsonPropertyName("baseUrl")]
	[SchemaFieldLabel(CompetitorTruckDriveSettingBaseUrlNameMessage.Key)]
	[SchemaFieldDescription(CompetitorTruckDriveSettingBaseUrlDescriptionMessage.Key)]
	public string? BaseUrl { get; init; }
}
