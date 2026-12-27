using System.Collections.Frozen;
using MarketSources.Models;
using Main.Modules.Product.Application.Interfaces.Services;
using ProducerEntity = Main.Entities.Product.Producer.Producer;

namespace Main.Modules.Product.Application.Models.Producer;

public sealed class SupplierProducerLookup(
	IProducerLookup inner,
	IReadOnlyDictionary<ProducerSupplierLookupKey, int> supplierMappings) : IProducerLookup
{
	private readonly FrozenDictionary<ProducerSupplierLookupKey, int> _supplierMappings =
		supplierMappings.ToFrozenDictionary();

	public int? ResolveId(string producer, MarketSourceKey? supplier = null)
	{
		if (string.IsNullOrWhiteSpace(producer))
			return null;

		if (supplier.HasValue)
		{
			var supplierKey = new ProducerSupplierLookupKey(
				supplier.Value,
				ProducerEntity.ToNormalizedName(producer));

			if (_supplierMappings.TryGetValue(supplierKey, out var producerId))
				return producerId;
		}

		return inner.ResolveId(producer);
	}
}

public readonly record struct ProducerSupplierLookupKey(MarketSourceKey Supplier, string NormalizedName);
