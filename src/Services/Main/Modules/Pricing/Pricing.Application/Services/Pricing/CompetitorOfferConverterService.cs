using Application.Common.Interfaces.Settings;
using Integrations.MarketSource.Models;
using Main.Modules.Currency.Abstractions.Interfaces;
using MarketSources.Models;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Entities.Offers;
using Pricing.Entities.Settings;

namespace Pricing.Application.Services.Pricing;

public class CompetitorOfferConverterService(
	ICurrencyLookup currencyLookup,
	ISettingsService settingsService) : ICompetitorOfferConverterService
{
	public async Task<OfferConversionResult> ConvertAsync(
		int productId,
		MarketSourceKey source,
		IReadOnlyList<MarketSourcePosition> positions,
		CancellationToken token = default)
	{
		var now = DateTime.UtcNow;
		var offerTtl = (await settingsService.GetOrDefault<PricingSetting>(token)).Data.CompetitorOfferTtl;
		var expiresAt = now.Add(offerTtl);

		var offers = new List<PriceOffer>();
		var notFoundCurrencies = new HashSet<string>();

		foreach (var position in positions)
		{
			if (position.PurchaseInfo is not { } purchase)
				continue;

			var currencyId = await currencyLookup.GetCurrencyIdAsync(purchase.PriceInfo.CurrencyCode, token);

			if (currencyId == null)
			{
				notFoundCurrencies.Add(purchase.PriceInfo.CurrencyCode);
				continue;
			}

			offers.Add(
				PriceOffer.CreateForCompetitor(
					productId,
					currencyId.Value,
					purchase.PriceInfo.Price,
					source,
					position.Id,
					position.WarehouseName,
					purchase.AvailableQuantity,
					purchase.MinimumPurchaseQuantity,
					purchase.QuantityCoefficient,
					purchase.DaysToRefund,
					GetDays(now, position.DeliveryInfo?.DeliveryDate),
					GetDays(now, position.DeliveryInfo?.GuaranteedDeliveryDate),
					position.DeliveryInfo?.DeliveryProbability ?? 0,
					expiresAt));
		}

		return new OfferConversionResult
		{
			Source = source,
			NotFoundCurrencies = notFoundCurrencies.ToList(),
			Offers = offers
		};
	}

	private static int? GetDays(DateTime now, DateTime? date)
		=> date is { } value ? Math.Max(0, (value.Date - now.Date).Days) : null;
}
