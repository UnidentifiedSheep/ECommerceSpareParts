using Abstractions;
using Application.Common;
using Application.Common.Behaviors;
using Application.Common.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Search.Reader.Application.Configs;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Projections;
using Search.Reader.Application.Services;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane;

namespace Search.Reader.Application;

public static class ServiceProvider
{
	public static IServiceCollection AddReaderApplicationLayer(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		SortByConfig.Configure();
		services.AddApplicationBase(
			ServicesDefinitions.Search,
			configuration,
			typeof(ServiceProvider).Assembly,
			typeof(ApplicationTransactionBehavior<,>),
			typeof(DbValidationBehavior<,>),
			typeof(CacheBehavior<,>));
		services.RemoveAll<IFusionCacheBackplane>();
		services.AddFusionCache();
		services.AddSingleton<ICatalogueCharacteristicsProvider, CatalogueCharacteristicsProvider>();
		services.RegisterProjectionProviders<ProductDtoProjectionProvider>();
		return services;
	}
}
