using System.Net;
using Extensions.Options;
using Integrations.Armtek;
using Integrations.Armtek.Interfaces;
using Integrations.Common;
using Integrations.Favorit;
using Integrations.MarketSource.Connections;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Settings;
using Integrations.Tmtr;
using Integrations.TruckDrive;
using Integrations.TruckDrive.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Integrations.MarketSource.DI;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddFavoriteIntegration<TConnectionProvider, TSettingsProvider>(
		this IServiceCollection services)
		where TConnectionProvider : class, IConnectionProvider<FavoritConnection>
		where TSettingsProvider : class, IMarketSourceSettingsProvider<FavoriteSettings>
	{
		services.AddMarketSourceBase();

		services.AddScoped<IConnectionProvider<FavoritConnection>, TConnectionProvider>();
		services.AddScoped<IMarketSourceSettingsProvider<FavoriteSettings>, TSettingsProvider>();

		services.AddHttpClient<IFavoritPartsClient, FavoritPartsClient>().AddDefaultResilenceHandler();

		services.AddScoped<IMarketSourceClient, FavoritPartsMarketSourceClient>();

		return services;
	}

	public static IServiceCollection
		AddTmtrIntegration<TConnectionProvider, TSettingsProvider>(this IServiceCollection services)
		where TConnectionProvider : class, IConnectionProvider<TmtrConnection>
		where TSettingsProvider : class, IMarketSourceSettingsProvider<TmtrSettings>
	{
		services.AddMarketSourceBase();

		services.AddScoped<IConnectionProvider<TmtrConnection>, TConnectionProvider>();
		services.AddScoped<IMarketSourceSettingsProvider<TmtrSettings>, TSettingsProvider>();

		services.AddHttpClient<ITmtrClient, TmtrClient>().AddDefaultResilenceHandler();

		services.AddScoped<IMarketSourceClient, TmtrMarketSourceClient>();

		return services;
	}

	public static IServiceCollection AddArmtekIntegration<TConnectionProvider, TSettingsProvider>(
		this IServiceCollection services)
		where TConnectionProvider : class, IConnectionProvider<ArmtekConnection>
		where TSettingsProvider : class, IMarketSourceSettingsProvider<ArmtekSettings>
	{
		services.AddMarketSourceBase();
		services.TryAddSingleton(TimeProvider.System);

		services.AddScoped<IConnectionProvider<ArmtekConnection>, TConnectionProvider>();
		services.AddScoped<IMarketSourceSettingsProvider<ArmtekSettings>, TSettingsProvider>();

		services.AddHttpClient<IArmtekClient, ArmtekClient>().AddDefaultResilenceHandler();

		services.AddScoped<IMarketSourceClient, ArmtekMarketSourceClient>();

		return services;
	}

	public static IServiceCollection AddTruckDriveIntegration<TConnectionProvider>(this IServiceCollection services)
		where TConnectionProvider : class, IConnectionProvider<TruckDriveConnection>
	{
		services.AddMarketSourceBase();
		services.TryAddSingleton(TimeProvider.System);

		services.AddScoped<IConnectionProvider<TruckDriveConnection>, TConnectionProvider>();

		services
			.AddHttpClient<ITruckDriveClient, TruckDriveClient>()
			.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
			{
				AutomaticDecompression = DecompressionMethods.All,
				UseCookies = true
			})
			.SetHandlerLifetime(TimeSpan.FromMinutes(30))
			.AddWebsiteResilenceHandler();

		services.AddScoped<IMarketSourceClient, TruckDriveMarketSourceClient>();

		return services;
	}

	public static IServiceCollection AddMarketSourceBase(this IServiceCollection services)
	{
		services.TryAddSingleton<ProjectJsonOptions>();
		services.TryAddScoped<IMarketSourceClientFactory, MarketSourceClientFactory>();
		return services;
	}
}
