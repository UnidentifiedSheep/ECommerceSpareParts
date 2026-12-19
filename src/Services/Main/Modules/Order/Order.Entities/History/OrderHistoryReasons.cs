using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public static class OrderHistoryReasons
{
	public static readonly HistoryReason Created = new("order.created", new HistoryOrderCreatedMessage());

	public static readonly HistoryReason Confirmed = new("order.confirmed", new HistoryOrderConfirmedMessage());

	public static readonly HistoryReason Cancelled = new("order.cancelled", new HistoryOrderCancelledMessage());

	public static readonly HistoryReason ItemAdded = new("order.item.added", new HistoryOrderItemAddedMessage());

	public static readonly HistoryReason ItemRemoved =
		new("order.item.removed", new HistoryOrderItemRemovedMessage());

	public static readonly HistoryReason ItemCountChanged =
		new("order.item.count.changed", new HistoryOrderItemCountChangedMessage());

	public static readonly HistoryReason ItemPriceChanged =
		new("order.item.price.changed", new HistoryOrderItemPriceChangedMessage());

	public static readonly HistoryReason ItemProductChanged =
		new("order.item.product.changed", new HistoryOrderItemProductChangedMessage());

	public static readonly HistoryReason CurrencyChanged =
		new("order.currency.changed", new HistoryOrderCurrencyChangedMessage());

	public static readonly HistoryReason StorageChanged =
		new("order.storage.changed", new HistoryOrderStorageChangedMessage());

	public static readonly HistoryReason UserChanged =
		new("order.user.changed", new HistoryOrderUserChangedMessage());

	public static readonly HistoryReason Issued = new("order.issued", new HistoryOrderIssuedMessage());

	public static readonly HistoryReason Returned = new("order.returned", new HistoryOrderReturnedMessage());

	public static readonly HistoryReason CompletedAutomatically =
		new("order.completed.auto", new HistoryOrderCompletedAutoMessage());

	public static readonly HistoryReason ReopenedAutomatically =
		new("order.reopened.auto", new HistoryOrderReopenedAutoMessage());

	public static readonly HistoryReason ProductMerged =
		new("order.product.merged", new HistoryOrderProductMergedMessage());
}
