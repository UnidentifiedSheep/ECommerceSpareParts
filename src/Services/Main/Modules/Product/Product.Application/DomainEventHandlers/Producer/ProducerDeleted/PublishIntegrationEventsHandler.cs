using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Contracts.Producer;
using Main.Entities.Product.DomainEvents.Producer;
using Main.Modules.Product.Application.Events;

namespace Main.Modules.Product.Application.DomainEventHandlers.Producer.ProducerDeleted;

public class PublishIntegrationEventsHandler(IIntegrationEventScope integrationEventScope)
	: BatchableDomainEventHandler<ProducerDeletedDomainEvent>
{
	public override Task Handle(
		Batch<ProducerDeletedDomainEvent> notification,
		CancellationToken cancellationToken)
	{
		integrationEventScope.AddRange(notification.Items
			.Select(x => x.ProducerId)
			.Distinct()
			.Select(id => new ProducerDeletedEvent { Id = id })
			.ToList());
		integrationEventScope.Add(new ProducerLookupChangedEvent());
		return Task.CompletedTask;
	}
}
