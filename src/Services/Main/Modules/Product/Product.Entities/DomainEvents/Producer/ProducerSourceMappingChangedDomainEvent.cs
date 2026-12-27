using Domain.Interfaces.Events;

namespace Main.Entities.Product.DomainEvents.Producer;

public sealed record ProducerSourceMappingChangedDomainEvent(int ProducerId)
	: IBatchableDomainEvent, IKeyedDomainEvent
{
	public string GetKey() => $"producer:{ProducerId}:source-mappings:changed";
}
