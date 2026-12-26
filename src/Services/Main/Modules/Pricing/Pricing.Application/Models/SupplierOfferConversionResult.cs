using MarketSources.Models;
using Pricing.Entities.Offers;

namespace Pricing.Application.Models;

public record SupplierOfferConversionResult
{
	public required MarketSourceKey Supplier { get; init; }

	public required IReadOnlyList<PriceOffer> Offers { get; init; }

	public required IReadOnlyList<string> NotFoundCurrencies { get; init; }
}
