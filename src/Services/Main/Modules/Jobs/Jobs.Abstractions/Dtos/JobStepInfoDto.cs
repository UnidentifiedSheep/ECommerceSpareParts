using System.Text.Json.Serialization;

namespace Application.Common.Dtos;

public record JobStepInfoDto
{
	[JsonPropertyName("key")]
	public required string Key { get; init; }

	[JsonPropertyName("systemName")]
	public required string SystemName { get; init; }

	[JsonPropertyName("maxAttempts")]
	public required int? MaxAttempts { get; init; }

	[JsonPropertyName("dependsOn")]
	public required IReadOnlyList<string> DependsOn { get; init; }
}
