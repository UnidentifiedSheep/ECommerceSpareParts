using Application.Common.Host;
using Application.Common.NamedObject;
using MarketSources.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NamedObject;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Suppliers.Application;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddSuppliersApplication(this IServiceCollection services)
	{
		var assembly = SuppliersApplicationAssembly.Value;

		services.AddSingleton<INamedObjectGroupRegistry, SuppliersNamedObjectGroupRegistry>();

		services
			.AddModuleApplication(assembly)
			.RegisterNamedObject<SettingDefinitionNamedObjectBase>(assembly)
			.RegisterNamedObject<IMarketSource>(objectsLifetime: ServiceLifetime.Singleton);

		return services;
	}
}
