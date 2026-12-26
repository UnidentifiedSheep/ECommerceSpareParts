using Integrations.Common;
using Integrations.Supplier.Models;
using Integrations.Supplier.Models.Requests;
using MarketSources.Models;

namespace Integrations.Supplier.Interfaces;

public interface ISupplier
{
	MarketSourceKey Supplier { get; }

	Task<Response<IReadOnlyList<SupplierProduct>>> GetProductsAsync(
		GetProductsRequest request,
		CancellationToken cancellationToken = default);

	Task<ConnectionCheck> CheckConnectionAsync(CancellationToken cancellationToken = default);
}
