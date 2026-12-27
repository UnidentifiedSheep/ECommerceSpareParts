using MarketSources.Models;
using Pricing.Entities.Settings;

namespace Pricing.Application.Static;

public static class CacheKeys
{
	public static class Currency
	{
		public static TimeSpan Ttl { get; } = TimeSpan.FromDays(1);

		public static string BaseCurrencyId => "currency:base";

		public static string CurrencyRate(int currencyId) => $"currency:{currencyId}:rate";
	}

	public static class Offer
	{
		public static class Ok
		{
			public static TimeSpan Ttl(PricingSettingData setting, string? storageCode)
				=> storageCode is null ? setting.CompetitorOfferTtl : setting.OfferTtl;

			public static string Key(
				MarketSourceKey source,
				int productId,
				string? storageCode)
				=> $"offer:refresh:ok:{source.ToString()}:{productId}:{storageCode}";
		}

		public static class Failed
		{
			public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

			public static string Key(
				MarketSourceKey source,
				int productId,
				string? storageCode)
				=> $"offer:refresh:failed:{source.ToString()}:{productId}:{storageCode}";
		}

		public static class Lock
		{
			public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

			public static string Key(
				MarketSourceKey source,
				int productId,
				string? storageCode)
				=> $"offer:refresh:lock:{source.ToString()}:{productId}:{storageCode}";
		}
	}

	public static class PriceAppliers
	{
		public static TimeSpan Ttl { get; } = TimeSpan.FromMinutes(60);

		public static string ConfigurationKey => "price-appliers:configuration:v1";
	}
}
