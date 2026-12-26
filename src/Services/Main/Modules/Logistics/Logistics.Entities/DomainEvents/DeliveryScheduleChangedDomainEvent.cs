using Domain.Interfaces.Events;
using MarketSources.Models;

namespace Main.Entities.Logistics.DomainEvents;

public sealed class DeliveryScheduleChangedDomainEvent(MarketSourceKey supplier, string storageCode)
	: IKeyedDomainEvent, IBatchableDomainEvent
{
	public MarketSourceKey Supplier { get; } = supplier;

	public string StorageCode { get; } = storageCode;

	public string GetKey() => $"delivery-schedule:{Supplier}:{StorageCode}:changed";
}
