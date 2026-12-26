using MarketSources.Models;

namespace Integrations.Supplier.Interfaces;

public interface ISupplierFactory
{
	ISupplier Create(MarketSourceKey supplier);

	Task<IReadOnlyList<ISupplier>> GetAvailableSuppliers(CancellationToken cancellationToken = default);
}
