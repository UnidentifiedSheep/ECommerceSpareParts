using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Product.Enrichment;
using MarketSources.Models;

namespace Main.Modules.Product.Application.Interfaces.Persistence;

public interface ISupplierProductRepository : IRepository<SupplierProduct, int>
{
	Task<IReadOnlyList<SupplierProduct>> GetBySupplierKeysAsync(
		MarketSourceKey supplier,
		IEnumerable<(string NormalizedSku, string Producer)> keys,
		CancellationToken cancellationToken = default);

	Task UpsertCrossesAsync(
		IEnumerable<SupplierProductCross> crosses,
		CancellationToken cancellationToken = default);
}
