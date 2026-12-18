using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Main.Entities.Sale.DomainEvents;
using Main.Modules.Sale.Abstractions.Models;

namespace Main.Modules.Sale.Application.DomainEventHandlers.SaleContentChanging;

public sealed class PublishSaleContentChangingHandler(IDomainEventScope eventScope)
	: BatchableDomainEventHandler<SaleContentChangingDomainEvent>
{
	public override Task Handle(
		Batch<SaleContentChangingDomainEvent> notification,
		CancellationToken cancellationToken)
	{
		foreach (var content in notification.Items.GroupBy(item => item.SaleContentId))
		{
			var changes = content.Aggregate(
				SaleContentChanges.None,
				(current, item) => current | (SaleContentChanges)(int)item.Changes);
			eventScope.Add(new Abstractions.SaleContentChanging(content.Key, changes));
		}

		return Task.CompletedTask;
	}
}
