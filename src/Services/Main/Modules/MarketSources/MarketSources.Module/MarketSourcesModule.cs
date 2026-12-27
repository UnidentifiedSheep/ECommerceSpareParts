using System.Reflection;
using Application.Common.Host;
using Integrations.MarketSource.DI;
using Main.Modules.MarketSources.Application;
using Main.Modules.MarketSources.Application.Services.Armtek;
using Main.Modules.MarketSources.Application.Services.Favorite;
using Main.Modules.MarketSources.Application.Services.Tmtr;
using Main.Modules.MarketSources.Application.Services.TruckDrive;
using Main.Modules.MarketSources.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Main.Modules.MarketSources;

public sealed class MarketSourcesModule : ModuleBase
{
	public override IReadOnlyCollection<Assembly> ConsumerAssemblies => [MarketSourcesApplicationAssembly.Value];

	public override void ConfigureServices(IServiceCollection services, IConfiguration configuration)
	{
		services.AddMarketSourcesApplication();
		services
			.AddFavoriteIntegration<FavoriteConnectionProvider, FavoriteSettingsProvider>()
			.AddTmtrIntegration<TmtrConnectionProvider, TmtrSettingsProvider>()
			.AddArmtekIntegration<ArmtekConnectionProvider, ArmtekSettingsProvider>()
			.AddTruckDriveIntegration<TruckDriveConnectionProvider>();
		services.AddMarketSourcesPersistence();
	}
}
