using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Interfaces;

public interface IProductIndexWriter
{
	Task ApplyUpdates(IReadOnlyCollection<ProductFieldUpdate> updates, CancellationToken cancellationToken = default);

	Task ApplyStockUpdates(
		IReadOnlyCollection<ProductStockUpdate> updates,
		CancellationToken cancellationToken = default);

	Task<long> DeleteDeletedBefore(DateTime deletedBefore, CancellationToken cancellationToken = default);
}
