using Main.Modules.Logistics.Abstractions.Models;
using MarketSources.Models;

namespace Main.Modules.Logistics.Abstractions.Interfaces;

public interface IDeliveryEstimator
{
	Task<IReadOnlyDictionary<DateOnly, DeliveryEstimate>> EstimateAsync(
		MarketSourceKey supplier,
		string storageCode,
		DateOnly from,
		IEnumerable<DateOnly> supplierDates,
		CancellationToken cancellationToken = default);

	Task<IReadOnlyDictionary<int, DateTime>> GetArrivalDatesAsync(
		MarketSourceKey supplier,
		string storageCode,
		DateTime from,
		IEnumerable<int> deliveryDays,
		CancellationToken cancellationToken = default);
}
