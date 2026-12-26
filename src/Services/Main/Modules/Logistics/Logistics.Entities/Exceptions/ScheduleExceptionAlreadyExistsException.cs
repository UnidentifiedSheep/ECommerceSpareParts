using Exceptions.Base.Localized;
using MarketSources.Models;

namespace Main.Entities.Logistics.Exceptions;

public class ScheduleExceptionAlreadyExistsException(MarketSourceKey supplier, string storageCode, DateOnly date)
	: LocalizedBadRequestException(
		DeliveryScheduleExceptionAlreadyExistsMessage.Instance,
		new
		{
			Supplier = supplier,
			StorageCode = storageCode,
			Date = date
		});
