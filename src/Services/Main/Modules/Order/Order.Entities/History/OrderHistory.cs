using Domain.CommonEntities.History;
using Main.Entities.Order.Enums.Orders;

namespace Main.Entities.Order.History;

public sealed class OrderHistory
{
	public Diff<OrderStatus?>? Status { get; set; }
	public Diff<OrderFulfillmentStatus?>? FulfillmentStatus { get; set; }
	public Diff<Guid?>? UserId { get; set; }
	public Diff<int?>? CurrencyId { get; set; }
	public Diff<string?>? StorageCode { get; set; }
	public Diff<Guid?>? ConfirmedByUserId { get; set; }
}
