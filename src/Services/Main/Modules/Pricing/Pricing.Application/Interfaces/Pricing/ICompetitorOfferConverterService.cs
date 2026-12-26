using Integrations.MarketSource.Models;
using MarketSources.Models;
using Pricing.Application.Models;

namespace Pricing.Application.Interfaces.Pricing;

public interface ICompetitorOfferConverterService
{
	Task<OfferConversionResult> ConvertAsync(
		int productId,
		MarketSourceKey source,
		IReadOnlyList<MarketSourcePosition> positions,
		CancellationToken token = default);
}
