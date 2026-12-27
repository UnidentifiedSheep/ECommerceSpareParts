using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Services;
using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Pricing.Application.Lrts.PriceCandidateCalculation;
using Pricing.Entities;
using Pricing.Entities.Offers;

namespace Pricing.Persistence.ProductMerging;

public sealed class PriceCandidateRecalculationMergeParticipant(
	UnifiedDbContext context,
	IJobService jobService,
	IJobProvider<PriceCandidateCalculationLrt, PriceCandidateCalculationState> recalculationJobs)
	: IProductMergeParticipant
{
	public int Order => 72;

	public string SystemName => "priceRecalculation";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantPriceRecalculationMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> Task.FromResult(0);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var storageCodes = await context.Set<PriceOffer>()
			.Where(x => x.ProductId == targetId && x.OfferForStorage != null)
			.Select(x => x.OfferForStorage!)
			.Distinct()
			.ToListAsync(cancellationToken);

		if (storageCodes.Count == 0)
			return;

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
		await context.SaveChangesAsync(cancellationToken);
	}
}
