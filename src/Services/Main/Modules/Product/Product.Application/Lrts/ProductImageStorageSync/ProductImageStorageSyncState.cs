using System.Text.Json.Serialization;
using Application.Common.Interfaces;
using Main.Entities.Product;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Modules.Product.Application.Lrts.ProductImageStorageSync;

public record ProductImageStorageSyncState : ProductImageStorageSyncInputState
{
	[JsonPropertyName("lastStorageKey")]
	public string? LastStorageKey { get; init; }

	[JsonPropertyName("total")]
	public int? Total { get; init; }

	[JsonPropertyName("processed")]
	public int Processed { get; init; }

	[JsonPropertyName("updated")]
	public int Updated { get; init; }

	[JsonPropertyName("missing")]
	public int Missing { get; init; }

	[JsonPropertyName("deleted")]
	public int Deleted { get; init; }
}

public record ProductImageStorageSyncInputState : IInputState
{
	[RequiredSchemaField]
	[SchemaFieldLabel(LrtProductImageStorageSyncOverwriteExistingNameMessage.Key)]
	[SchemaFieldDescription(LrtProductImageStorageSyncOverwriteExistingDescriptionMessage.Key)]
	[JsonPropertyName("overwriteExisting")]
	public bool OverwriteExisting { get; init; }

	[RequiredSchemaField]
	[SchemaFieldLabel(LrtProductImageStorageSyncDeleteMissingNameMessage.Key)]
	[SchemaFieldDescription(LrtProductImageStorageSyncDeleteMissingDescriptionMessage.Key)]
	[JsonPropertyName("deleteMissing")]
	public bool DeleteMissing { get; init; }

	[SchemaInputControl(InputControlType.TextField)]
	[SchemaFieldLabel(LrtProductImageStorageSyncMaxMissingRatioNameMessage.Key)]
	[SchemaFieldDescription(LrtProductImageStorageSyncMaxMissingRatioDescriptionMessage.Key)]
	[JsonPropertyName("maxMissingRatio")]
	public double MaxMissingRatio { get; init; } = 0.5;

	[SchemaInputControl(InputControlType.TextField)]
	[SchemaFieldLabel(LrtProductImageStorageSyncMinCheckedForMissingRatioNameMessage.Key)]
	[SchemaFieldDescription(LrtProductImageStorageSyncMinCheckedForMissingRatioDescriptionMessage.Key)]
	[JsonPropertyName("minCheckedForMissingRatio")]
	public int MinCheckedForMissingRatio { get; init; } = 50;

	[SchemaInputControl(InputControlType.TextField)]
	[SchemaFieldLabel(LrtProductImageStorageSyncMaxDeletedNameMessage.Key)]
	[SchemaFieldDescription(LrtProductImageStorageSyncMaxDeletedDescriptionMessage.Key)]
	[JsonPropertyName("maxDeleted")]
	public int MaxDeleted { get; init; } = 1000;

	public void ValidateState()
	{
		if (MaxMissingRatio is < 0 or > 1)
			throw new InvalidOperationException("Max missing ratio must be between 0 and 1.");
		if (MinCheckedForMissingRatio < 1)
			throw new InvalidOperationException("Min checked for missing ratio must be greater than zero.");
		if (MaxDeleted < 0)
			throw new InvalidOperationException("Max deleted must not be negative.");
	}
}
