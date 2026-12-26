using Application.Common.Interfaces.Settings;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Settings;
using Main.Entities.MarketSources.Settings.MarketSource;

namespace Main.Modules.MarketSources.Application.Services.Armtek;

public class ArmtekSettingsProvider(ISettingsService settingsService) : IMarketSourceSettingsProvider<ArmtekSettings>
{
	public async Task<ArmtekSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
	{
		var settings = (await settingsService.GetOrDefault<ArmtekSupplierSetting>(cancellationToken)).Data;

		return new ArmtekSettings
		{
			Storages = settings
				.Storages
				.Select(x => new ArmtekStoragePoint
				{
					StorageCode = x.StorageCode,
					DeliveryMode = x.DeliveryMode,
					PointCode = x.PointCode
				})
				.ToList()
		};
	}
}
