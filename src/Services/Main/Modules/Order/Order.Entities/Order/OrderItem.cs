using System.Linq.Expressions;
using Domain;
using Domain.Interfaces;
using Domain.Validation;
using Exceptions;
using Main.Entities.Order.Enums.Orders;

namespace Main.Entities.Order.Order;

public class OrderItem : Entity<OrderItem, int>, ILinqEntity<OrderItem, int>
{
	private readonly List<OrderFulfillment> _fulfillments = [];

	private OrderItem() { }

	private OrderItem(Guid orderId, int productId, int count)
	{
		OrderId = orderId;
		SetProductId(productId);
		SetCount(count);
	}

	public int Id { get; private set; }
	public Guid OrderId { get; private set; }
	public int ProductId { get; private set; }
	public int Count { get; private set; }

	public decimal? UnitPrice { get; private set; }
	public decimal? DiscountedPrice { get; private set; }
	public string? SignedPrice { get; private set; }
	public PriceOrigin PriceOrigin { get; private set; }

	public Order Order { get; private set; } = null!;
	public IReadOnlyList<OrderFulfillment> Fulfillments => _fulfillments;

	public decimal? EffectivePrice => DiscountedPrice ?? UnitPrice;
	public int IssuedQuantity => _fulfillments.Sum(x => x.Quantity);
	public int RemainingQuantity => Count - IssuedQuantity;
	public bool IsFullyIssued => IssuedQuantity >= Count;

	public static Expression<Func<OrderItem, int>> GetKeySelector() => x => x.Id;

	public static Expression<Func<OrderItem, bool>> GetEqualityExpression(int key) => x => x.Id == key;

	internal static OrderItem Create(Guid orderId, int productId, int count) => new(orderId, productId, count);

	internal void SetPrice(decimal? unitPrice, decimal? discountedPrice)
	{
		EnsureNotIssued();

		UnitPrice = unitPrice?
			.EnsureMaxDecimalPlaces(2, OrderItemInvalidMessage.Instance)
			.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);

		DiscountedPrice = discountedPrice?
			.EnsureMaxDecimalPlaces(2, OrderItemInvalidMessage.Instance)
			.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);

		if (DiscountedPrice.HasValue && (UnitPrice is null || DiscountedPrice > UnitPrice))
			throw new InvalidInputException(OrderItemInvalidMessage.Instance);

		SignedPrice = null;
		PriceOrigin = UnitPrice.HasValue ? PriceOrigin.Manual : PriceOrigin.None;
	}

	internal void SetCount(int count)
	{
		count.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);
		if (count < IssuedQuantity)
			throw new InvalidInputException(OrderItemCountBelowIssuedMessage.Instance);

		Count = count;
	}

	internal void SetProductId(int productId)
	{
		EnsureNotIssued();
		ProductId = productId.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);
	}

	internal void EnsureNotIssued()
	{
		if (_fulfillments.Count > 0)
			throw new InvalidInputException(OrderItemIssuedMessage.Instance);
	}

	internal void Issue(int saleContentId, int quantity)
	{
		if (_fulfillments.Any(x => x.SaleContentId == saleContentId))
			throw new InvalidOperationException("The sale content is already issued for this item.");

		if (quantity > RemainingQuantity)
			throw new InvalidInputException(OrderIssueQuantityExceededMessage.Instance);

		_fulfillments.Add(OrderFulfillment.Create(this, saleContentId, quantity));
	}

	internal bool Return(int saleContentId)
	{
		var fulfillment = _fulfillments.FirstOrDefault(x => x.SaleContentId == saleContentId);
		if (fulfillment is null)
			return false;

		fulfillment.MarkReturned();
		_fulfillments.Remove(fulfillment);
		return true;
	}

	public override int GetId() => Id;
}
