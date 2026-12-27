using Exceptions.Base.Localized;
using MarketSources.Models;

namespace Main.Entities.Logistics.Exceptions;

public class ScheduleExceptionNotFoundException(MarketSourceKey supplier, string storageCode, DateOnly date)
	: LocalizedNotFoundException(
		DeliveryScheduleExceptionNotFoundMessage.Instance,
		new
		{
			Supplier = supplier,
			StorageCode = storageCode,
			Date = date
		});
