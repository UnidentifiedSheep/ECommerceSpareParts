using Locan.Core.Interfaces.Localizers;
using Main.Modules.MarketSources.Application.Dtos;
using MarketSources.Extensions;
using MarketSources.Interfaces;

namespace Main.Modules.MarketSources.Application.Extensions;

public static class MarketSourceExtensions
{
	public static MarketSourceDto ToDto(this IMarketSource source, IContextualLocalizer localizer)
		=> new()
		{
			Key = source.Key,
			Name = localizer.Get(source.NameLocalizationMessage),
			Roles = source.Roles.Split()
				.Select(role => new MarketSourceRoleDto
				{
					Role = role, Name = localizer.Get(role.GetNameMessage())
				})
				.ToArray()
		};
}
