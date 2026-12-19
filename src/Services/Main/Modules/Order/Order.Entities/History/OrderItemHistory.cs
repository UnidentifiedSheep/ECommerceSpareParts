using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public sealed class OrderItemHistory
{
	public int ProductId { get; set; }
	public Diff<int?>? Product { get; set; }
	public Diff<int?>? Count { get; set; }
	public Diff<decimal?>? UnitPrice { get; set; }
	public Diff<decimal?>? DiscountedPrice { get; set; }
}
