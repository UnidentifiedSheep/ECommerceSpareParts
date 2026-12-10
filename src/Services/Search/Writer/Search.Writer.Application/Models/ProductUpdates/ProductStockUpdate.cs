namespace Search.Writer.Application.Models.ProductUpdates;

public sealed record ProductStockUpdate(
	int ProductId,
	IReadOnlyDictionary<string, int> Stocks,
	DateTime UpdatedAt,
	bool IsSnapshot);
