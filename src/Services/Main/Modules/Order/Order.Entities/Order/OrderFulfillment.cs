using System.Linq.Expressions;
using Domain;
using Domain.CommonEntities.History;
using Domain.Interfaces;
using Domain.Validation;
using Main.Entities.Order.History;

namespace Main.Entities.Order.Order;

public sealed class OrderFulfillment : Entity<OrderFulfillment, OrderFulfillmentKey>,
	ILinqEntity<OrderFulfillment, OrderFulfillmentKey>
{
	private OrderFulfillment() { }

	private OrderFulfillment(OrderItem orderItem, int saleContentId, int quantity)
	{
		OrderItem = orderItem;
		OrderItemId = orderItem.Id;
		SaleContentId = saleContentId.EnsureGreaterThan(
			0,
			() => new InvalidOperationException("Sale content ID must be greater than 0."));
		Quantity = quantity.EnsureGreaterThan(
			0,
			() => new InvalidOperationException("Issued quantity must be greater than 0."));

		AddHistoryReason(Reason(OrderHistoryReasons.Issued, orderItem.ProductId));
	}

	public int OrderItemId { get; private set; }
	public int SaleContentId { get; private set; }
	public int Quantity { get; private set; }

	public OrderItem OrderItem { get; private set; } = null!;

	public static Expression<Func<OrderFulfillment, OrderFulfillmentKey>> GetKeySelector()
		=> x => new OrderFulfillmentKey(x.OrderItemId, x.SaleContentId);

	public static Expression<Func<OrderFulfillment, bool>> GetEqualityExpression(OrderFulfillmentKey key)
		=> x => x.OrderItemId == key.OrderItemId && x.SaleContentId == key.SaleContentId;

	internal static OrderFulfillment Create(OrderItem orderItem, int saleContentId, int quantity)
		=> new(orderItem, saleContentId, quantity);

	internal void MarkReturned() => AddHistoryReason(Reason(OrderHistoryReasons.Returned, OrderItem.ProductId));

	private EntityHistoryReason Reason(HistoryReason reason, int productId)
		=> reason.Create()
			.With("SaleContent", OrderHistorySources.SaleContent, SaleContentId)
			.With("Product", OrderHistorySources.Product, productId)
			.With("Quantity", Quantity);

	public override OrderFulfillmentKey GetId() => new(OrderItemId, SaleContentId);
}

public readonly record struct OrderFulfillmentKey(int OrderItemId, int SaleContentId) : ICompositeKey
{
	public object[] ToArray() => [OrderItemId, SaleContentId];
}
