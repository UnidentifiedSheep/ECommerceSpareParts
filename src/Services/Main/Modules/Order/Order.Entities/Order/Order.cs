using Domain;
using Domain.Extensions;
using Domain.Interfaces;
using Domain.Validation;
using Exceptions;
using Main.Entities.Order.Enums.Orders;
using System.Linq.Expressions;

namespace Main.Entities.Order.Order;

public class Order : AuditableEntity<Order, Guid>, ILinqEntity<Order, Guid>, IVersionable<uint>
{
	private readonly List<OrderItem> _items = [];

	private Order() { }

	private Order(
		Guid organizationId,
		Guid? userId,
		int currencyId,
		OrderSource source)
	{
		Id = Guid.NewGuid();
		OrganizationId = organizationId.EnsureNotEqual(Guid.Empty, OrderInputInvalidMessage.Instance);
		UserId = userId?.EnsureNotEqual(Guid.Empty, OrderInputInvalidMessage.Instance);
		CurrencyId = currencyId.EnsureGreaterThan(0, OrderInputInvalidMessage.Instance);
		Source = source;
		Status = OrderStatus.Pending;
		FulfillmentStatus = OrderFulfillmentStatus.None;
	}

	public Guid Id { get; }
	public Guid OrganizationId { get; private set; }
	public Guid? UserId { get; private set; }
	public int CurrencyId { get; private set; }
	public string? StorageCode { get; private set; }
	public OrderSource Source { get; private set; }
	public OrderStatus Status { get; private set; }
	public OrderFulfillmentStatus FulfillmentStatus { get; private set; }

	public Guid? ConfirmedByUserId { get; private set; }
	public DateTime? ConfirmedAt { get; private set; }
	public IReadOnlyList<OrderItem> Items => _items;

	public bool IsPending => Status == OrderStatus.Pending;

	public uint RowVersion { get; private set; }

	public static Expression<Func<Order, Guid>> GetKeySelector() => x => x.Id;

	public static Expression<Func<Order, bool>> GetEqualityExpression(Guid key) => x => x.Id == key;

	public static Order CreateManual(
		Guid organizationId,
		Guid? userId,
		int currencyId)
		=> new(
			organizationId,
			userId,
			currencyId,
			OrderSource.Manual);

	public static Order CreateOnline(
		Guid organizationId,
		Guid userId,
		int currencyId)
		=> new(
			organizationId,
			userId,
			currencyId,
			OrderSource.Online);

	public OrderItem AddItem(
		int productId,
		int count,
		decimal? unitPrice = null,
		decimal? discountedPrice = null)
	{
		EnsureEditable();
		EnsurePricedWhenConfirmed(unitPrice);

		var item = OrderItem.Create(
			Id,
			productId,
			count);
		if (unitPrice.HasValue || discountedPrice.HasValue)
			item.SetPrice(unitPrice, discountedPrice);

		_items.Add(item);
		RecalculateFulfillment();

		return item;
	}

	public void RemoveItem(OrderItem item)
	{
		CheckIfBelongs(item);
		EnsureEditable();
		item.EnsureNotIssued();

		_items.Remove(item);
		RecalculateFulfillment();
	}

	public void ChangeItemPrice(OrderItem item, decimal? unitPrice, decimal? discountedPrice)
	{
		CheckIfBelongs(item);

		if (item.UnitPrice == unitPrice && item.DiscountedPrice == discountedPrice) return;

		EnsureEditable();
		EnsurePricedWhenConfirmed(unitPrice);
		item.SetPrice(unitPrice, discountedPrice);
	}

	public void ChangeItemCount(OrderItem item, int count)
	{
		CheckIfBelongs(item);

		if (item.Count == count) return;

		EnsureEditable();
		item.SetCount(count);
		RecalculateFulfillment();
	}

	public void ChangeItemProduct(OrderItem item, int productId)
	{
		CheckIfBelongs(item);

		if (item.ProductId == productId) return;

		EnsureEditable();
		item.SetProductId(productId);
	}

	public void ChangeCurrency(int currencyId)
	{
		if (CurrencyId == currencyId) return;

		EnsureEditable();
		if (_items.Any(item => item.Fulfillments.Count > 0))
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);

		CurrencyId = currencyId.EnsureGreaterThan(0, OrderInputInvalidMessage.Instance);
	}

	public void ChangeStorage(string? storageCode)
	{
		var normalized = storageCode.TrimSafe();
		if (string.IsNullOrEmpty(normalized))
			normalized = null;

		if (StorageCode == normalized) return;

		EnsureEditable();
		StorageCode = normalized;
	}

	public void ChangeUser(Guid? userId)
	{
		if (UserId == userId)
			return;

		if (!IsPending)
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);

		userId?.EnsureNotEqual(Guid.Empty, OrderChangeNotAllowedMessage.Instance);

		UserId = userId;
	}

	public void Confirm(Guid? confirmedBy)
	{
		if (!IsPending)
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);

		if (_items.Count == 0)
			throw new InvalidInputException(OrderItemsInvalidMessage.Instance);

		if (_items.Any(item => item.UnitPrice is null))
			throw new InvalidInputException(OrderItemPriceRequiredMessage.Instance);

		Status = OrderStatus.Confirmed;
		ConfirmedAt = DateTime.UtcNow;
		ConfirmedByUserId = confirmedBy;
		RecalculateFulfillment();
	}

	public void Cancel()
	{
		EnsureEditable();
		Status = OrderStatus.Cancelled;
	}

	public void EnsureCanIssue(OrderItem item, int quantity)
	{
		CheckIfBelongs(item);

		if (Status != OrderStatus.Confirmed)
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);

		quantity.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);

		if (quantity > item.RemainingQuantity)
			throw new InvalidInputException(OrderIssueQuantityExceededMessage.Instance);
	}

	public OrderFulfillment Issue(OrderItem item, int saleContentId, int quantity)
	{
		EnsureCanIssue(item, quantity);

		item.Issue(saleContentId, quantity);
		RecalculateFulfillment();

		return item.Fulfillments[^1];
	}

	public void ChangeIssuedQuantity(int saleContentId, int quantity)
	{
		var item = _items.FirstOrDefault(x => x.Fulfillments.Any(fulfillment => fulfillment.SaleContentId == saleContentId))
			?? throw new InvalidOperationException($"Sale content {saleContentId} is not issued by order {Id}.");
		var fulfillment = item.Fulfillments.Single(x => x.SaleContentId == saleContentId);
		var delta = quantity - fulfillment.Quantity;
		if (delta == 0)
			return;

		quantity.EnsureGreaterThan(0, OrderItemInvalidMessage.Instance);
		if (delta > 0)
			EnsureCanIssue(item, delta);

		fulfillment.SetQuantity(quantity);
		RecalculateFulfillment();
	}

	public void Return(int saleContentId)
	{
		var returned = false;
		foreach (var item in _items)
			returned |= item.Return(saleContentId);

		if (returned)
			RecalculateFulfillment();
	}

	private void RecalculateFulfillment()
	{
		var issued = _items.Sum(item => item.IssuedQuantity);
		FulfillmentStatus = issued == 0
			? OrderFulfillmentStatus.None
			: _items.All(item => item.IsFullyIssued)
				? OrderFulfillmentStatus.Full
				: OrderFulfillmentStatus.Partial;

		switch (Status)
		{
			case OrderStatus.Confirmed when FulfillmentStatus == OrderFulfillmentStatus.Full:
				Status = OrderStatus.Completed;
				AddHistoryReason(HistoryOrderCompletedAutoMessage.Instance);
				break;
			case OrderStatus.Completed when FulfillmentStatus != OrderFulfillmentStatus.Full:
				Status = OrderStatus.Confirmed;
				AddHistoryReason(HistoryOrderReopenedAutoMessage.Instance);
				break;
		}
	}

	private void EnsurePricedWhenConfirmed(decimal? unitPrice)
	{
		if (Status == OrderStatus.Confirmed && unitPrice is null)
			throw new InvalidInputException(OrderItemPriceRequiredMessage.Instance);
	}

	private void EnsureEditable()
	{
		if (Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);
	}

	private void CheckIfBelongs(OrderItem item)
	{
		if (!_items.Contains(item))
			throw new InvalidInputException(OrderItemNotFoundMessage.Instance);
	}

	public override Guid GetId() => Id;
}
