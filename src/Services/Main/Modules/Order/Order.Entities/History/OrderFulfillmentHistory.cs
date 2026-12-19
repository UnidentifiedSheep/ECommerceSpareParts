using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;

namespace Main.Entities.Order.History;

public sealed class OrderFulfillmentHistory : IHistoryModel
{
	public int SaleContentId { get; set; }
	public Diff<int?>? Quantity { get; set; }
}
