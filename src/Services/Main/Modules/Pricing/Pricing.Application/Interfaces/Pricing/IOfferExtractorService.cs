using MarketSources.Enums;
using Pricing.Application.Models;

namespace Pricing.Application.Interfaces.Pricing;

public interface IOfferExtractorService
{
	Task<bool> NeedsRefresh(
		MarketSourceRoles roles,
		string? storageCode,
		int productId,
		CancellationToken token = default);

	Task<OfferExtractionResult[]> ExtractOffers(
		MarketSourceRoles roles,
		string? storageCode,
		int productId,
		CancellationToken token = default);
}
