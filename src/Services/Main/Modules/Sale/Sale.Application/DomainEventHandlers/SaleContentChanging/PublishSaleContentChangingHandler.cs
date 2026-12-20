using Application.Common.Abstractions;
using Application.Common.Interfaces.Events;
using Application.Common.Services.Events;
using Main.Entities.Sale.DomainEvents;
using Main.Entities.Sale.Enums;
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
				(current, item) => current | Map(item.Changes));
			eventScope.Add(new Abstractions.SaleContentChanging(content.Key, changes, content.Last().Count));
		}

		return Task.CompletedTask;
	}

	private static SaleContentChanges Map(SaleContentChangeKinds kinds)
		=> (kinds.HasFlag(SaleContentChangeKinds.Count) ? SaleContentChanges.Count : SaleContentChanges.None) |
			(kinds.HasFlag(SaleContentChangeKinds.Price) ? SaleContentChanges.Price : SaleContentChanges.None) |
			(kinds.HasFlag(SaleContentChangeKinds.Currency) ? SaleContentChanges.Currency : SaleContentChanges.None) |
			(kinds.HasFlag(SaleContentChangeKinds.Removed) ? SaleContentChanges.Removed : SaleContentChanges.None);
}
