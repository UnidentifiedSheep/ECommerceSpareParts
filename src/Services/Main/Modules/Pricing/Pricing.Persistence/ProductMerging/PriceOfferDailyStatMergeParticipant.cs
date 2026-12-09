using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Pricing.Entities;
using Pricing.Entities.Offers;

namespace Pricing.Persistence.ProductMerging;

public sealed class PriceOfferDailyStatMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 71;

	public string SystemName => "priceOfferDailyStats";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantPriceOfferDailyStatsMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<PriceOfferDailyStat>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var stats = context.Set<PriceOfferDailyStat>();

		await stats
			.Where(x => x.ProductId == sourceId)
			.Where(x => !stats.Any(t =>
				t.ProductId == targetId &&
				t.Source == x.Source &&
				t.ForStorage == x.ForStorage &&
				t.Day == x.Day &&
				t.CurrencyId == x.CurrencyId &&
				t.PurchasePrice == x.PurchasePrice))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await stats.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
