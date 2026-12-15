using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Repositories;
using Application.Common.Services.Events;
using Contracts.Producer;
using Main.Entities.Product.DomainEvents.Producer;
using Main.Modules.Product.Application.Events;
using Microsoft.EntityFrameworkCore;
using ProducerEntity = Main.Entities.Product.Producer.Producer;

namespace Main.Modules.Product.Application.DomainEventHandlers.Producer.ProducerCreated;

public class PublishIntegrationEventsHandler(
	IIntegrationEventScope integrationEventScope,
	IReadRepository<ProducerEntity, int> repository)
	: BatchableDomainEventHandler<ProducerCreatedDomainEvent>
{
	public override async Task Handle(
		Batch<ProducerCreatedDomainEvent> notification,
		CancellationToken cancellationToken)
	{
		var ids = notification.Items
			.Select(x => x.Producer.Id == 0
				? throw new InvalidOperationException(
					"Producer must have an Id before integration events are created. Call save changes before.")
				: x.Producer.Id)
			.Distinct()
			.ToArray();
		var updatedAt = DateTime.UtcNow;
		var events = await repository.Query
			.Where(producer => ids.Contains(producer.Id))
			.Select(producer => new ProducerUpdatedEvent
			{
				Id = producer.Id,
				Name = producer.Name,
				Description = producer.Description,
				Aliases = producer.Aliases.Select(alias => alias.Alias).OrderBy(alias => alias).ToList(),
				UpdatedAt = updatedAt
			})
			.ToListAsync(cancellationToken);

		integrationEventScope.AddRange(events);
		integrationEventScope.Add(new ProducerLookupChangedEvent());
	}
}
