using System.Text.Json.Serialization;

namespace Application.Common.Dtos;

public record JobStepDto
{
	[JsonPropertyName("key")]
	public required string Key { get; init; }

	[JsonPropertyName("job")]
	public required JobDto Job { get; init; }

	[JsonPropertyName("dependsOn")]
	public required IReadOnlyList<string> DependsOn { get; init; }
}
