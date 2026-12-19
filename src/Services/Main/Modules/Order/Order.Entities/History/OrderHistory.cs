using Main.Entities.Order.Enums.Orders;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;

namespace Main.Entities.Order.History;

public sealed class OrderHistory : IHistoryModel
{
	public Diff<OrderStatus?>? Status { get; set; }
	public Diff<OrderFulfillmentStatus?>? FulfillmentStatus { get; set; }
	public Diff<Guid?>? UserId { get; set; }
	public Diff<int?>? CurrencyId { get; set; }
	public Diff<string?>? StorageCode { get; set; }
	public Diff<Guid?>? ConfirmedByUserId { get; set; }
}
