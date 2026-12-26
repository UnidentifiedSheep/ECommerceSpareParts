using Integrations.MarketSource.Models;
using MarketSources.Models;
using Pricing.Application.Models;

namespace Pricing.Application.Interfaces.Pricing;

public interface ISupplierOfferConverterService
{
	Task<IReadOnlyList<SupplierOfferConversionResult>> ConvertAsync(
		int productId,
		string storageCode,
		IReadOnlyDictionary<MarketSourceKey, IReadOnlyList<MarketSourcePosition>> offers,
		CancellationToken token = default);

	Task<SupplierOfferConversionResult> ConvertAsync(
		int productId,
		string storageCode,
		MarketSourceKey supplier,
		IReadOnlyList<MarketSourcePosition> positions,
		CancellationToken token = default);
}
