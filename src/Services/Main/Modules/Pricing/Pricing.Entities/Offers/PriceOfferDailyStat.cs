using System.Linq.Expressions;
using Domain;
using Domain.Interfaces;
using MarketSources.Models;

namespace Pricing.Entities.Offers;

public class PriceOfferDailyStat : Entity<PriceOfferDailyStat, long>,
	ILinqEntity<PriceOfferDailyStat, long>
{
	private PriceOfferDailyStat()
	{
	}

	public long Id { get; private set; }

	public DateOnly Day { get; private set; }

	public int ProductId { get; private set; }

	public MarketSourceKey Source { get; private set; }

	public string? ForStorage { get; private set; }

	public int CurrencyId { get; private set; }

	public decimal PurchasePrice { get; private set; }

	public int OffersCount { get; private set; }

	public DateTime FirstSeenAt { get; private set; }

	public DateTime LastSeenAt { get; private set; }

	public static Expression<Func<PriceOfferDailyStat, long>> GetKeySelector() => x => x.Id;

	public static Expression<Func<PriceOfferDailyStat, bool>> GetEqualityExpression(long key) => x => x.Id == key;

	public static PriceOfferDailyStat Create(
		int productId,
		MarketSourceKey source,
		string? forStorage,
		int currencyId,
		decimal purchasePrice,
		int offersCount,
		DateTime seenAt)
		=> new()
		{
			Day = DateOnly.FromDateTime(seenAt),
			ProductId = productId,
			Source = source,
			ForStorage = forStorage,
			CurrencyId = currencyId,
			PurchasePrice = purchasePrice,
			OffersCount = offersCount,
			FirstSeenAt = seenAt,
			LastSeenAt = seenAt
		};

	public static PriceOfferDailyStat Merge(PriceOfferDailyStat left, PriceOfferDailyStat right)
		=> new()
		{
			Day = left.Day,
			ProductId = left.ProductId,
			Source = left.Source,
			ForStorage = left.ForStorage,
			CurrencyId = left.CurrencyId,
			PurchasePrice = left.PurchasePrice,
			OffersCount = left.OffersCount + right.OffersCount,
			FirstSeenAt = left.FirstSeenAt < right.FirstSeenAt ? left.FirstSeenAt : right.FirstSeenAt,
			LastSeenAt = left.LastSeenAt > right.LastSeenAt ? left.LastSeenAt : right.LastSeenAt
		};

	public override long GetId() => Id;

	public PriceOfferDailyStatKey GetNaturalKey()
		=> new(
			ProductId,
			Source,
			ForStorage,
			Day,
			CurrencyId,
			PurchasePrice);
}

public readonly record struct PriceOfferDailyStatKey(
	int ProductId,
	MarketSourceKey Source,
	string? ForStorage,
	DateOnly Day,
	int CurrencyId,
	decimal PurchasePrice);
