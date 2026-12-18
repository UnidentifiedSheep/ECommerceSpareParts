using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public static class OrderHistoryReasons
{
	public static readonly HistoryReason Issued = new("order.issued", HistoryOrderIssuedMessage.Instance);

	public static readonly HistoryReason Returned = new("order.returned", HistoryOrderReturnedMessage.Instance);

	public static readonly HistoryReason CompletedAutomatically =
		new("order.completed.auto", HistoryOrderCompletedAutoMessage.Instance);

	public static readonly HistoryReason ReopenedAutomatically =
		new("order.reopened.auto", HistoryOrderReopenedAutoMessage.Instance);

	public static readonly HistoryReason ProductMerged =
		new("order.product.merged", HistoryOrderProductMergedMessage.Instance);
}
