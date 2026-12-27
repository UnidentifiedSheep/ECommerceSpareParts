using System.Text.Json.Serialization;
using MarketSources.Enums;

namespace Main.Modules.MarketSources.Application.Dtos;

public record MarketSourceRoleDto
{
	[JsonPropertyName("role")]
	[JsonConverter(typeof(JsonStringEnumConverter))]
	public required MarketSourceRoles Role { get; init; }

	[JsonPropertyName("name")]
	public required string Name { get; init; }
}
