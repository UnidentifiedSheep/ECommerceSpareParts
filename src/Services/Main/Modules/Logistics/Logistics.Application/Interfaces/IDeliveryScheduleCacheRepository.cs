using Main.Modules.Logistics.Application.Dtos;
using MarketSources.Models;

namespace Main.Modules.Logistics.Application.Interfaces;

public interface IDeliveryScheduleCacheRepository
{
	Task<DeliveryScheduleDto?> GetAsync(
		MarketSourceKey supplier,
		string storageCode,
		CancellationToken cancellationToken = default);

	Task InvalidateAsync(
		MarketSourceKey supplier,
		string storageCode,
		CancellationToken cancellationToken = default);
}
