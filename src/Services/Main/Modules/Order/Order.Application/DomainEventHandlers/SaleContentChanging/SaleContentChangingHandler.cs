using Application.Common.Abstractions;
using Application.Common.Interfaces.Repositories;
using Application.Common.Services.Events;
using Exceptions;
using Main.Entities;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Interfaces.Persistence;
using Main.Modules.Sale.Abstractions.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Order.Application.DomainEventHandlers.SaleContentChanging;

public sealed class SaleContentChangingHandler(
	IReadRepository<OrderItem, int> items,
	IOrderRepository orders)
	: BatchableDomainEventHandler<Sale.Abstractions.SaleContentChanging>
{
	private const SaleContentChanges ForbiddenChanges =
		SaleContentChanges.Count | SaleContentChanges.Price | SaleContentChanges.Currency;

	public override async Task Handle(
		Batch<Sale.Abstractions.SaleContentChanging> notification,
		CancellationToken cancellationToken)
	{
		var changes = notification.Items
			.GroupBy(item => item.SaleContentId)
			.ToDictionary(
				group => group.Key,
				group => group.Aggregate(SaleContentChanges.None, (current, item) => current | item.Changes));
		var saleContentIds = changes.Keys.ToArray();

		var issued = await items.Query
			.SelectMany(item => item.Fulfillments.Select(fulfillment => new
			{
				fulfillment.SaleContentId,
				item.OrderId
			}))
			.Where(x => saleContentIds.Contains(x.SaleContentId))
			.ToListAsync(cancellationToken);
		if (issued.Count == 0)
			return;

		if (issued.Any(x => IsForbidden(changes[x.SaleContentId])))
			throw new InvalidInputException(OrderSaleContentIssuedMessage.Instance);

		var returned = issued.Where(x => changes[x.SaleContentId].HasFlag(SaleContentChanges.Removed)).ToArray();
		if (returned.Length == 0)
			return;

		var orderIds = returned.Select(x => x.OrderId).Distinct().ToArray();
		var loaded = await orders.ListForUpdateAsync(orderIds, cancellationToken);

		foreach (var order in loaded)
		foreach (var saleContentId in returned
					.Where(x => x.OrderId == order.Id)
					.Select(x => x.SaleContentId))
			order.Return(saleContentId);
	}

	private static bool IsForbidden(SaleContentChanges changes)
		=> !changes.HasFlag(SaleContentChanges.Removed) && (changes & ForbiddenChanges) != 0;
}
