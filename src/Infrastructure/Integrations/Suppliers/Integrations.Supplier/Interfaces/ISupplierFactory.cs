using MarketSources.Enums;
using MarketSources.Models;

namespace Integrations.Supplier.Interfaces;

public interface ISupplierFactory
{
	ISupplier Create(MarketSourceKey supplier);

	Task<IReadOnlyList<ISupplier>> GetAvailableSuppliers(
		MarketSourceRoles roles,
		CancellationToken cancellationToken = default);
}
