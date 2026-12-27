using Integrations.MarketSource.Models;
using MarketSources.Models;
using Pricing.Application.Models;
using Pricing.Entities.Offers;

namespace Pricing.Application.Interfaces.Pricing;

public interface IOfferRefreshService
{
	Task<IReadOnlyList<PriceOffer>> ApplyExtractedOffersAsync(
		DateTime extractedAt,
		int productId,
		string storageCode,
		IReadOnlyList<OfferExtractionResult> extracted,
		CancellationToken token = default);

	Task<IReadOnlyList<PriceOffer>> ApplyCompetitorOffersAsync(
		DateTime extractedAt,
		int productId,
		IReadOnlyList<OfferExtractionResult> extracted,
		CancellationToken token = default);

	Task<IReadOnlyList<PriceOffer>> RefreshCompetitorOffersAsync(
		DateTime extractedAt,
		MarketSourceKey source,
		IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>> positions,
		CancellationToken token = default);

	Task<IReadOnlyList<PriceOffer>> RefreshOffersAsync(
		int productId,
		string storageCode,
		IReadOnlyDictionary<MarketSourceKey, IReadOnlyList<MarketSourcePosition>> supplierPositions,
		CancellationToken token = default);

	Task<IReadOnlyList<PriceOffer>> RefreshOffersAsync(
		DateTime dataExtractionTime,
		string storageCode,
		MarketSourceKey supplier,
		IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>> supplierPositions,
		CancellationToken token = default);
}
