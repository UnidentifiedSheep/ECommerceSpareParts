using FluentValidation;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace Application.Common.Extensions;

public static class MarketSourceRuleBuilderExtensions
{
	public static IRuleBuilderOptions<T, MarketSourceKey> MarketSourceWithRole<T>(
		this IRuleBuilder<T, MarketSourceKey> rule,
		INamedObjectRegistry<IMarketSource> registry,
		MarketSourceRoles roles)
		=> rule
			.Must(key => registry.All.Any(source => source.Key == key && source.HasAnyRole(roles)))
			.WithLocalizableError(MarketSourceUnavailableMessage.Instance);
}
