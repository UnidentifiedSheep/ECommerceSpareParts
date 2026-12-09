using System.Text.Json.Serialization;
using Domain.CommonEnums;
using SchemaGeneration.Abstractions.Models;

namespace Application.Common.Dtos;

public record JobInfoDto
{
	[JsonPropertyName("systemName")]
	public required string SystemName { get; init; }

	[JsonPropertyName("kind")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	public required JobKind Kind { get; init; }

	[JsonPropertyName("name")]
	public required string Name { get; init; }

	[JsonPropertyName("description")]
	public required string Description { get; init; }

	[JsonPropertyName("initStateSchema")]
	public required ObjectSchema InitStateSchema { get; init; }

	[JsonPropertyName("steps")]
	public required IReadOnlyList<JobStepInfoDto>? Steps { get; init; }
}
