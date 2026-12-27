using Integrations.Common;
using Integrations.MarketSource.Connections;

namespace Infrastructure.Tests.Integrations.TruckDrive;

internal sealed class StubConnectionProvider : IConnectionProvider<TruckDriveConnection>
{
	private static readonly TruckDriveConnection Connection = new() { BaseUrl = "https://truckdrive.ru" };

	public Task<TruckDriveConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
		=> Task.FromResult(Connection);

	public Task<ConnectionCheck<TruckDriveConnection>> CheckConnectionAsync(
		CancellationToken cancellationToken = default)
		=> Task.FromResult(new ConnectionCheck<TruckDriveConnection>(true, Connection));

	Task<ConnectionCheck> IConnectionProvider.CheckConnectionAsync(CancellationToken cancellationToken)
		=> Task.FromResult(new ConnectionCheck(true));
}
