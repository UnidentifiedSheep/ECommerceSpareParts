using Bogus;
using Main.Entities.Order.Order;
using Tests.Abstractions;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.DataBuilders.Order;

public sealed class OrderItemBuilder(Faker faker) : BuilderBase<OrderItem>(faker)
{
	public DomainOrder Order { get; private set; } = DomainOrder.CreateManual(
		Guid.NewGuid(),
		null,
		1);

	public int ProductId { get; private set; } = faker.Random.Int(1, 10_000);
	public int Count { get; private set; } = 1;
	public decimal? UnitPrice { get; private set; }
	public decimal? DiscountedPrice { get; private set; }

	public OrderItemBuilder WithOrder(DomainOrder order)
	{
		Order = order;
		return this;
	}

	public OrderItemBuilder WithProductId(int productId)
	{
		ProductId = productId;
		return this;
	}

	public OrderItemBuilder WithCount(int count)
	{
		Count = count;
		return this;
	}

	public OrderItemBuilder WithPrice(decimal unitPrice, decimal? discountedPrice = null)
	{
		UnitPrice = unitPrice;
		DiscountedPrice = discountedPrice;
		return this;
	}

	public override OrderItem Build()
	{
		var item = OrderItem.Create(
			Order.Id,
			ProductId,
			Count);
		if (UnitPrice.HasValue)
			item.SetPrice(UnitPrice, DiscountedPrice);
		return item;
	}
}
