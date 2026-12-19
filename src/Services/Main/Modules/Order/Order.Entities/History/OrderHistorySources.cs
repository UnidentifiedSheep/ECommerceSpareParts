using Domain.CommonEntities.History;

namespace Main.Entities.Order.History;

public static class OrderHistorySources
{
	public static readonly HistorySource<int> SaleContent = new("SaleContent");

	public static readonly HistorySource<int> Product = new("Product");

	public static readonly HistorySource<Guid> User = new("User");

	public static readonly HistorySource<int> Currency = new("Currency");
}
