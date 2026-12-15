using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Contracts.Characteristics;
using Domain.Events;
using CharacteristicEntity = Main.Entities.Product.Product.Characteristic;

namespace Main.Modules.Product.Application.DomainEventHandlers.Characteristic.CharacteristicCreated;

internal sealed class PublishIntegrationEventsHandler(IIntegrationEventScope integrationEventScope)
	: BatchableDomainEventHandler<EntityCreatedDomainEvent<CharacteristicEntity>>
{
	public override Task Handle(
		Batch<EntityCreatedDomainEvent<CharacteristicEntity>> notification,
		CancellationToken cancellationToken)
	{
		var updatedAt = DateTime.UtcNow;
		integrationEventScope.AddRange(notification.Items
			.Select(item => item.Entity)
			.DistinctBy(characteristic => characteristic.Id)
			.Select(characteristic => new CharacteristicUpdatedEvent
			{
				Id = characteristic.Id == 0
					? throw new InvalidOperationException(
						"Characteristic must have an Id before integration events are created. Call save changes before.")
					: characteristic.Id,
				Name = characteristic.Name,
				NormalizedName = characteristic.NormalizedName,
				UpdatedAt = updatedAt
			})
			.ToList());
		return Task.CompletedTask;
	}
}
