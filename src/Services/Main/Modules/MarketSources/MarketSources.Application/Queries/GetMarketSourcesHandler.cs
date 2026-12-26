using Application.Common.Interfaces.Cqrs;
using Locan.Core.Interfaces.Localizers;
using Main.Modules.MarketSources.Application.Dtos;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using NamedObject.Core.Interfaces;

namespace Main.Modules.MarketSources.Application.Queries;

public record GetMarketSourcesQuery(MarketSourceRoles Roles) : IQuery<GetMarketSourcesResult>;

public record GetMarketSourcesResult(IReadOnlyList<MarketSourceDto> Sources);

public class GetMarketSourcesHandler(
	INamedObjectRegistry<IMarketSource> registry,
	IContextualLocalizer localizer) : IQueryHandler<GetMarketSourcesQuery, GetMarketSourcesResult>
{
	public Task<GetMarketSourcesResult> Handle(
		GetMarketSourcesQuery request,
		CancellationToken cancellationToken)
	{
		var sources = registry.All
			.Where(source => request.Roles == MarketSourceRoles.None || source.HasAnyRole(request.Roles))
			.Select(source => new MarketSourceDto
			{
				Key = source.Key,
				Name = localizer.Get(source.NameLocalizationMessage),
				Roles = source.Roles.Split()
					.Select(role => new MarketSourceRoleDto
					{
						Role = role, Name = localizer.Get(role.GetNameMessage())
					})
					.ToArray()
			})
			.OrderBy(source => source.Name, StringComparer.CurrentCultureIgnoreCase)
			.ToArray();

		return Task.FromResult(new GetMarketSourcesResult(sources));
	}
}
