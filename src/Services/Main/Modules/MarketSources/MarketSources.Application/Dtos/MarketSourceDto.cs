using System.Text.Json.Serialization;
using MarketSources.Models;

namespace Main.Modules.MarketSources.Application.Dtos;

public record MarketSourceDto
{
	[JsonPropertyName("key")]
	public required MarketSourceKey Key { get; init; }

	[JsonPropertyName("name")]
	public required string Name { get; init; }

	[JsonPropertyName("roles")]
	public required IReadOnlyList<MarketSourceRoleDto> Roles { get; init; }
}
