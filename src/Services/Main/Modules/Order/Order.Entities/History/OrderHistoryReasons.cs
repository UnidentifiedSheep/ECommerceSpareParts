using System.Globalization;
using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public static class OrderHistoryReasons
{
	public static EntityHistoryReason Created() => EntityHistoryReason.From(HistoryOrderCreatedMessage.Create());

	public static EntityHistoryReason Confirmed() => EntityHistoryReason.From(HistoryOrderConfirmedMessage.Create());

	public static EntityHistoryReason Cancelled() => EntityHistoryReason.From(HistoryOrderCancelledMessage.Create());

	public static EntityHistoryReason CompletedAutomatically()
		=> EntityHistoryReason.From(HistoryOrderCompletedAutoMessage.Create());

	public static EntityHistoryReason ReopenedAutomatically()
		=> EntityHistoryReason.From(HistoryOrderReopenedAutoMessage.Create());

	public static EntityHistoryReason ItemAdded(int productId, int count)
		=> EntityHistoryReason.From(HistoryOrderItemAddedMessage.Create(Product(productId), count));

	public static EntityHistoryReason ItemRemoved(int productId, int count)
		=> EntityHistoryReason.From(HistoryOrderItemRemovedMessage.Create(Product(productId), count));

	public static EntityHistoryReason ItemCountChanged(int productId, int oldCount, int newCount)
		=> EntityHistoryReason.From(HistoryOrderItemCountChangedMessage.Create(Product(productId), oldCount, newCount));

	public static EntityHistoryReason ItemPriceChanged(int productId, decimal? oldPrice, decimal? newPrice)
		=> EntityHistoryReason.From(HistoryOrderItemPriceChangedMessage.Create(
			Product(productId),
			Price(oldPrice),
			Price(newPrice)));

	public static EntityHistoryReason ItemProductChanged(int oldProductId, int newProductId)
		=> EntityHistoryReason.From(HistoryOrderItemProductChangedMessage.Create(
			Product(oldProductId),
			Product(newProductId)));

	public static EntityHistoryReason CurrencyChanged(int oldCurrencyId, int newCurrencyId)
		=> EntityHistoryReason.From(HistoryOrderCurrencyChangedMessage.Create(
			HistoryReference.Of(OrderHistorySources.Currency, oldCurrencyId),
			HistoryReference.Of(OrderHistorySources.Currency, newCurrencyId)));

	public static EntityHistoryReason StorageChanged(string? oldStorageCode, string? newStorageCode)
		=> EntityHistoryReason.From(HistoryOrderStorageChangedMessage.Create(
			oldStorageCode ?? string.Empty,
			newStorageCode ?? string.Empty));

	public static EntityHistoryReason UserChanged(Guid? oldUserId, Guid? newUserId)
		=> EntityHistoryReason.From(HistoryOrderUserChangedMessage.Create(
			HistoryReference.Of(OrderHistorySources.User, oldUserId),
			HistoryReference.Of(OrderHistorySources.User, newUserId)));

	public static EntityHistoryReason Issued(int saleContentId, int productId, int quantity)
		=> EntityHistoryReason.From(HistoryOrderIssuedMessage.Create(Product(productId), quantity))
			.With("SaleContent", OrderHistorySources.SaleContent, saleContentId);

	public static EntityHistoryReason Returned(int saleContentId, int productId, int quantity)
		=> EntityHistoryReason.From(HistoryOrderReturnedMessage.Create(Product(productId), quantity))
			.With("SaleContent", OrderHistorySources.SaleContent, saleContentId);

	public static EntityHistoryReason ProductMerged(int sourceProductId, int targetProductId)
		=> EntityHistoryReason.From(HistoryOrderProductMergedMessage.Create(
			Product(sourceProductId),
			Product(targetProductId)));

	private static string Product(int productId) => HistoryReference.Of(OrderHistorySources.Product, productId);

	private static string Price(decimal? price) => price?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
}
