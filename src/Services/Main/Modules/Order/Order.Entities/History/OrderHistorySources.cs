using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public static class OrderHistorySources
{
	public static readonly HistorySource<int> SaleContent =
		new("SaleContent", HistorySourceSaleContentMessage.Instance);

	public static readonly HistorySource<int> Product = new("Product", HistorySourceProductMessage.Instance);
}
