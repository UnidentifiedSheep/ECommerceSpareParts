using HotChocolate;
using Main.Modules.MarketSources.Application.Dtos;
using MarketSources.Models;

namespace Main.Api.GraphQl.MarketSources.Types;

[GraphQLName("MarketSource")]
public sealed record GqlMarketSource([property: GraphQLIgnore] MarketSourceDto Dto)
{
	[GraphQLName("key")]
	public MarketSourceKey Key => Dto.Key;

	[GraphQLName("name")]
	public string Name => Dto.Name;

	[GraphQLName("roles")]
	public IReadOnlyList<GqlMarketSourceRoleInfo> Roles
		=> Dto.Roles.Select(role => new GqlMarketSourceRoleInfo(role)).ToArray();
}
