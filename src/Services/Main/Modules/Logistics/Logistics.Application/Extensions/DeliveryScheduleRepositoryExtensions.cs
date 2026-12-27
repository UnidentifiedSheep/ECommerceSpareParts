using Application.Common.Interfaces.Repositories;
using Main.Entities.Logistics.Exceptions;
using Main.Entities.Logistics.Schedule;
using MarketSources.Models;

namespace Main.Modules.Logistics.Application.Extensions;

public static class DeliveryScheduleRepositoryExtensions
{
	public static async Task<DeliverySchedule> GetRequired(
		this IRepository<DeliverySchedule, DeliveryScheduleKey> repository,
		MarketSourceKey supplier,
		string storageCode,
		CancellationToken cancellationToken)
	{
		var key = new DeliveryScheduleKey(supplier, storageCode.Trim());

		var criteria = Criteria<DeliverySchedule>
			.New()
			.Include(x => x.Exceptions)
			.Track()
			.Where(x => x.Supplier == key.Supplier && x.StorageCode == key.StorageCode)
			.Build();

		return await repository.FirstOrDefaultAsync(criteria, cancellationToken)
			?? throw new DeliveryScheduleNotFoundException(key);
	}
}
