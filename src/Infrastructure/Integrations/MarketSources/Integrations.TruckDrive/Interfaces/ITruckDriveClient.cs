using Integrations.Common;
using Integrations.TruckDrive.Models;

namespace Integrations.TruckDrive.Interfaces;

public interface ITruckDriveClient
{
	Task<Response<TruckDriveOffersPage>> GetOffersAsync(
		string number,
		string brand,
		bool withAnalogues,
		CancellationToken token = default);

	Task<Response<IReadOnlyList<TruckDriveStoreDescription>>> GetStoreDescriptionsAsync(
		IReadOnlyCollection<string> storeIds,
		CancellationToken token = default);
}
