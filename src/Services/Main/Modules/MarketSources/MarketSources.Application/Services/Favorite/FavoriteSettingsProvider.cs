using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Settings;

namespace Main.Modules.MarketSources.Application.Services.Favorite;

public class FavoriteSettingsProvider : IMarketSourceSettingsProvider<FavoriteSettings>
{
	public Task<FavoriteSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
		=> Task.FromResult(
			new FavoriteSettings
			{
				MaxDaysToDelivery = 2, MinDaysToDelivery = 1
			}); //TODO: settings should be taken from main.
}
