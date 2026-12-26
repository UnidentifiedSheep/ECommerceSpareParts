using Microsoft.Extensions.DependencyInjection;
using Persistence.Extensions;

namespace Main.Modules.MarketSources.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddMarketSourcesPersistence(this IServiceCollection services)
		=> services.AddDbContextModule<MarketSourcesDbContextModule>();
}
