using Application.Common.Interfaces.Settings;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Settings;
using Main.Entities.MarketSources.Settings.MarketSource;

namespace Main.Modules.MarketSources.Application.Services.Tmtr;

public class TmtrSettingsProvider(ISettingsService settingsService) : IMarketSourceSettingsProvider<TmtrSettings>
{
	public async Task<TmtrSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
	{
		var settings = (await settingsService.GetOrDefault<TmtrSupplierSetting>(cancellationToken)).Data;
		if (settings.GuaranteedDeliveryOffsetDays < 0)
			throw new InvalidOperationException("TMTR guaranteed delivery offset cannot be negative.");

		return new TmtrSettings
		{
			GuaranteedDeliveryOffsetDays = settings.GuaranteedDeliveryOffsetDays
		};
	}
}
