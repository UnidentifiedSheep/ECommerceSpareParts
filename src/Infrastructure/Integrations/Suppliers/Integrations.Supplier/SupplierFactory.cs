using Integrations.Supplier.Interfaces;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace Integrations.Supplier;

public class SupplierFactory(
	IEnumerable<ISupplier> suppliers,
	INamedObjectRegistry<IMarketSource> marketSources) : ISupplierFactory
{
	private readonly Dictionary<MarketSourceKey, ISupplier> _suppliers =
		suppliers.ToDictionary(s => s.Supplier);

	public ISupplier Create(MarketSourceKey supplier) => _suppliers[supplier];

	public async Task<IReadOnlyList<ISupplier>> GetAvailableSuppliers(
		MarketSourceRoles roles,
		CancellationToken cancellationToken = default)
	{
		var suppliers = _suppliers.Values
			.Where(x => marketSources.GetBySystemName(x.Supplier).HasAnyRole(roles))
			.ToList();

		var tasks = suppliers.Select(x => x.CheckConnectionAsync(cancellationToken)).ToList();

		var results = await Task.WhenAll(tasks);

		return suppliers.Where((_, i) => results[i].CanUse).ToList();
	}
}
