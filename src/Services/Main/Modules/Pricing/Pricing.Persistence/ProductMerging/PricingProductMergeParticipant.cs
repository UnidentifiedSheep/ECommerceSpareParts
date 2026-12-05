using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Services;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Pricing.Application.Lrts.PriceCandidateCalculation;
using Pricing.Entities.Offers;

namespace Pricing.Persistence.ProductMerging;

public sealed class PricingProductMergeParticipant(
	UnifiedDbContext context,
	IJobService jobService,
	IJobProvider<PriceCandidateCalculationLrt, PriceCandidateCalculationState> recalculationJobs)
	: IProductMergeParticipant
{
	public int Order => 70;

	public async Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> await context.Set<PriceOffer>().CountAsync(x => x.ProductId == sourceId, cancellationToken) +
			await context.Set<PriceOfferDailyStat>().CountAsync(x => x.ProductId == sourceId, cancellationToken) +
			await context.Set<PriceOfferRefreshState>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var storageCodes = await context.Set<PriceOffer>()
			.Where(x => x.ProductId == sourceId)
			.Select(x => x.OfferForStorage)
			.Distinct()
			.ToListAsync(cancellationToken);

		await MergeOffersAsync(sourceId, targetId, cancellationToken);
		await MergeDailyStatsAsync(sourceId, targetId, cancellationToken);

		await context.Set<PriceOfferRefreshState>()
			.Where(x => x.ProductId == sourceId)
			.ExecuteDeleteAsync(cancellationToken);

		if (storageCodes.Count > 0)
			await jobService.TryEnqueueJobsAsync(
				storageCodes
					.Select(storageCode => recalculationJobs.Create(
						new PriceCandidateCalculationState
						{
							ProductId = targetId,
							StorageCode = storageCode
						}))
					.ToList(),
				cancellationToken);
	}

	private async Task MergeOffersAsync(int sourceId, int targetId, CancellationToken cancellationToken)
	{
		var offers = context.Set<PriceOffer>();

		await offers
			.Where(x => x.ProductId == sourceId)
			.Where(x => !offers.Any(t =>
				t.ProductId == targetId &&
				t.Source == x.Source &&
				t.SourceKey == x.SourceKey &&
				t.OfferForStorage == x.OfferForStorage))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await offers.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}

	private async Task MergeDailyStatsAsync(int sourceId, int targetId, CancellationToken cancellationToken)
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
