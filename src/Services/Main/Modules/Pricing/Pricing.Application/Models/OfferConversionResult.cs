using MarketSources.Models;
using Pricing.Entities.Offers;

namespace Pricing.Application.Models;

public record OfferConversionResult
{
	public required MarketSourceKey Source { get; init; }

	public required IReadOnlyList<PriceOffer> Offers { get; init; }

	public required IReadOnlyList<string> NotFoundCurrencies { get; init; }
}
