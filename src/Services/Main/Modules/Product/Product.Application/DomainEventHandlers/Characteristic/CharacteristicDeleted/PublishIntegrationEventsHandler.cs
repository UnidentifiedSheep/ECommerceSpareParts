using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Contracts.Characteristics;
using Domain.Events;
using CharacteristicEntity = Main.Entities.Product.Product.Characteristic;

namespace Main.Modules.Product.Application.DomainEventHandlers.Characteristic.CharacteristicDeleted;

internal sealed class PublishIntegrationEventsHandler(IIntegrationEventScope integrationEventScope)
	: BatchableDomainEventHandler<EntityDeletedDomainEvent<CharacteristicEntity, int>>
{
	public override Task Handle(
		Batch<EntityDeletedDomainEvent<CharacteristicEntity, int>> notification,
		CancellationToken cancellationToken)
	{
		integrationEventScope.AddRange(notification.Items
			.Select(item => item.Id)
			.Distinct()
			.Select(id => new CharacteristicDeletedEvent { Id = id })
			.ToList());
		return Task.CompletedTask;
	}
}
