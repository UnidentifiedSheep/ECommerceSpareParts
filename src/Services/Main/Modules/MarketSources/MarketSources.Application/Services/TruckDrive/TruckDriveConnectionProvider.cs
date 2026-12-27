using Application.Common.Interfaces.Settings;
using Integrations.Common;
using Integrations.MarketSource.Connections;
using Main.Entities.MarketSources.Settings.MarketSource;
using Main.Entities.Suppliers.Settings.MarketSource;

namespace Main.Modules.MarketSources.Application.Services.TruckDrive;

public class TruckDriveConnectionProvider(ISettingsService settingsService) : IConnectionProvider<TruckDriveConnection>
{
	public async Task<TruckDriveConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
	{
		var check = await CheckConnectionAsync(cancellationToken);
		if (!check.CanUse || check.Connection is null)
			throw new InvalidOperationException(
				$"Competitor cannot be used. Reason: {check.Reason}. Message: {check.Message}");

		return check.Connection;
	}

	async Task<ConnectionCheck> IConnectionProvider.
		CheckConnectionAsync(CancellationToken cancellationToken)
		=> await CheckConnectionAsync(cancellationToken);

	public async Task<ConnectionCheck<TruckDriveConnection>> CheckConnectionAsync(
		CancellationToken cancellationToken = default)
	{
		var settings = (await settingsService.GetOrDefault<TruckDriveCompetitorSetting>(cancellationToken)).Data;
		if (!settings.IsEnabled)
			return Unavailable(ConnectionUnavailableReason.Disabled, "TruckDrive integration is disabled");

		if (string.IsNullOrWhiteSpace(settings.BaseUrl))
			return Unavailable(ConnectionUnavailableReason.InvalidConfiguration, "TruckDrive BaseUrl is empty");

		return new ConnectionCheck<TruckDriveConnection>(
			true,
			new TruckDriveConnection
			{
				BaseUrl = settings.BaseUrl
			});
	}

	private static ConnectionCheck<TruckDriveConnection> Unavailable(
		ConnectionUnavailableReason reason,
		string message)
		=> new(
			false,
			null,
			reason,
			message);
}
