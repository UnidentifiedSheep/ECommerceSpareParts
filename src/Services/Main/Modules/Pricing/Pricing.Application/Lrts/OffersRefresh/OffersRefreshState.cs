using System.Text.Json.Serialization;
using Application.Common.Interfaces;
using Pricing.Entities;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Pricing.Application.Lrts.OffersRefresh;

public class OffersRefreshState : IInputState
{
	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.Product, "id")]
	[RequiredSchemaField]
	[SchemaFieldDescription(LrtOffersRefreshProductIdDescriptionMessage.Key)]
	[SchemaFieldLabel(LrtOffersRefreshProductIdNameMessage.Key)]
	[JsonPropertyName("productId")]
	public required int ProductId { get; init; }

	[SchemaInputControl(InputControlType.EntitySelector)]
	[SchemaDependsOnEntity(SchemaEntity.Storage, "code")]
	[SchemaFieldDescription(LrtOffersRefreshStorageCodeDescriptionMessage.Key)]
	[SchemaFieldLabel(LrtOffersRefreshStorageCodeNameMessage.Key)]
	[JsonPropertyName("storageCode")]
	public string? StorageCode { get; init; }

	public void ValidateState()
	{
	}
}
