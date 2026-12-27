using HotChocolate;
using Main.Modules.MarketSources.Application.Dtos;
using MarketSources.Enums;

namespace Main.Api.GraphQl.MarketSources.Types;

[GraphQLName("MarketSourceRoleInfo")]
public sealed record GqlMarketSourceRoleInfo([property: GraphQLIgnore] MarketSourceRoleDto Dto)
{
	[GraphQLName("role")]
	public MarketSourceRoles Role => Dto.Role;

	[GraphQLName("name")]
	public string Name => Dto.Name;
}
