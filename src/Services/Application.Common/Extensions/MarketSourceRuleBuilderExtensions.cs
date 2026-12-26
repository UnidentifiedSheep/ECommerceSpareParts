using FluentValidation;
using MarketSources.Interfaces;
using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace Application.Common.Extensions;

public static class MarketSourceRuleBuilderExtensions
{
	public static IRuleBuilderOptions<T, MarketSourceKey> KnownMarketSource<T>(
		this IRuleBuilder<T, MarketSourceKey> rule,
		INamedObjectRegistry<IMarketSource> registry)
		=> rule
			.Must(key => registry.All.Any(source => source.Key == key))
			.WithLocalizableError(MarketSourceUnknownMessage.Instance);
}
