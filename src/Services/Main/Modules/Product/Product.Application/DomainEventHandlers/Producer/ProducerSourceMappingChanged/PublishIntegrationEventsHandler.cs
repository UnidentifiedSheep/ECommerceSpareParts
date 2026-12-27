using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Main.Entities.Product.DomainEvents.Producer;
using Main.Modules.Product.Application.Events;

namespace Main.Modules.Product.Application.DomainEventHandlers.Producer.ProducerSourceMappingChanged;

public sealed class PublishIntegrationEventsHandler(IIntegrationEventScope integrationEvents)
	: BatchableDomainEventHandler<ProducerSourceMappingChangedDomainEvent>
{
	public override Task Handle(
		Batch<ProducerSourceMappingChangedDomainEvent> notification,
		CancellationToken cancellationToken)
	{
		integrationEvents.Add(new ProducerLookupChangedEvent());
		return Task.CompletedTask;
	}
}
