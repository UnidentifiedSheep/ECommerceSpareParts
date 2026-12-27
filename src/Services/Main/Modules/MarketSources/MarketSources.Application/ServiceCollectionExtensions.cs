using Application.Common.Host;
using Application.Common.NamedObject;
using MarketSources.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NamedObject;

namespace Main.Modules.MarketSources.Application;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddMarketSourcesApplication(this IServiceCollection services)
	{
		var assembly = MarketSourcesApplicationAssembly.Value;

		services
			.AddModuleApplication(assembly)
			.RegisterNamedObject<SettingDefinitionNamedObjectBase>(assembly)
			.RegisterNamedObject<IMarketSource>(objectsLifetime: ServiceLifetime.Singleton);

		return services;
	}
}
