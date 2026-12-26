using System.Linq.Expressions;
using Domain;
using Domain.Interfaces;
using Domain.Validation;
using MarketSources.Models;

namespace Pricing.Entities.Offers;

public class PriceOfferRefreshState : Entity<PriceOfferRefreshState, long>,
	ILinqEntity<PriceOfferRefreshState, long>
{
	private PriceOfferRefreshState()
	{
	}

	public long Id { get; private set; }

	public int ProductId { get; private set; }

	public MarketSourceKey Source { get; private set; }

	public string? StorageCode { get; private set; }

	public DateTime? LastOffersUpdatedAt { get; private set; }

	public int LastOffersCount { get; private set; }

	public static Expression<Func<PriceOfferRefreshState, long>> GetKeySelector() => x => x.Id;

	public static Expression<Func<PriceOfferRefreshState, bool>> GetEqualityExpression(long key) => x => x.Id == key;

	public static PriceOfferRefreshState Create(
		int productId,
		MarketSourceKey source,
		string? storageCode)
		=> new()
		{
			ProductId = productId,
			Source = source,
			StorageCode = storageCode
		};

	public void OffersUpdated(DateTime offersUpdatedAt, int offersCount)
	{
		LastOffersCount = offersCount.EnsureNonNegative(() =>
			new InvalidOperationException("Offers count cannot be negative"));

		LastOffersUpdatedAt = offersUpdatedAt;
	}

	public override long GetId() => Id;

	public PriceOfferRefreshStateKey GetNaturalKey()
		=> new(
			ProductId,
			Source,
			StorageCode);
}

public readonly record struct PriceOfferRefreshStateKey(int ProductId, MarketSourceKey Source, string? StorageCode);
