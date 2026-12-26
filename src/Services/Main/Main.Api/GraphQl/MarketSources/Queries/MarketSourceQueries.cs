using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using Main.Api.GraphQl.MarketSources.Types;
using Main.Modules.MarketSources.Application.Queries;
using MarketSources.Enums;
using MediatR;

namespace Main.Api.GraphQl.MarketSources.Queries;

public sealed class MarketSourceQueries
{
	[GraphQLName("list")]
	[RequireAllPermissions(PermissionCodes.OPTIONS_GET)]
	public async Task<IReadOnlyList<GqlMarketSource>> GetListAsync(
		IReadOnlyCollection<MarketSourceRoles>? roles,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetMarketSourcesQuery((roles ?? []).Aggregate(MarketSourceRoles.None, (result, role) => result | role)),
			cancellationToken);
		return result.Sources.Select(source => new GqlMarketSource(source)).ToArray();
	}
}
