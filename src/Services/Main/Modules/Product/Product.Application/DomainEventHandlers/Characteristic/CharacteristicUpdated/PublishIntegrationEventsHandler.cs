using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Repositories;
using Application.Common.Services.Events;
using Contracts.Characteristics;
using Domain.Events;
using Microsoft.EntityFrameworkCore;
using CharacteristicEntity = Main.Entities.Product.Product.Characteristic;

namespace Main.Modules.Product.Application.DomainEventHandlers.Characteristic.CharacteristicUpdated;

internal sealed class PublishIntegrationEventsHandler(
	IIntegrationEventScope integrationEventScope,
	IReadRepository<CharacteristicEntity, int> repository)
	: BatchableDomainEventHandler<EntityUpdatedDomainEvent<CharacteristicEntity, int>>
{
	public override async Task Handle(
		Batch<EntityUpdatedDomainEvent<CharacteristicEntity, int>> notification,
		CancellationToken cancellationToken)
	{
		var ids = notification.Items.Select(item => item.Id).Distinct().ToArray();
		var characteristics = await repository.Query
			.Where(characteristic => ids.Contains(characteristic.Id))
			.Select(characteristic => new { characteristic.Id, characteristic.Name, characteristic.NormalizedName })
			.ToListAsync(cancellationToken);

		var updatedAt = DateTime.UtcNow;
		integrationEventScope.AddRange(characteristics
			.Select(characteristic => new CharacteristicUpdatedEvent
			{
				Id = characteristic.Id,
				Name = characteristic.Name,
				NormalizedName = characteristic.NormalizedName,
				UpdatedAt = updatedAt
			})
			.ToList());
	}
}
