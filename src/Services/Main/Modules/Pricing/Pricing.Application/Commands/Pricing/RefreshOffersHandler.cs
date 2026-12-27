using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Services;
using MarketSources.Enums;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Lrts.OffersRefresh;
using Pricing.Entities.Offers;

namespace Pricing.Application.Commands.Pricing;

public record RefreshOffersCommand(int ProductId, string? StorageCode, bool Deferred = false)
	: ICommand<RefreshOffersResult>;

public record RefreshOffersResult(IReadOnlyList<PriceOffer> CreatedOffers);

public class RefreshOffersHandler(
	IOfferExtractorService extractorService,
	IApplicationTransaction transaction,
	IJobService jobService,
	IJobProvider<OffersRefreshLrt, OffersRefreshState> jobProvider)
	: ICommandHandler<RefreshOffersCommand, RefreshOffersResult>
{
	public async Task<RefreshOffersResult> Handle(
		RefreshOffersCommand request,
		CancellationToken cancellationToken)
	{
		var roles = request.StorageCode is null ? MarketSourceRoles.Competitor : MarketSourceRoles.Supplier;

		if (request.Deferred)
		{
			await EnqueueIfNeededAsync(request, roles, cancellationToken);
			return new RefreshOffersResult([]);
		}

		var extracted = await extractorService.ExtractOffers(
			roles,
			request.StorageCode,
			request.ProductId,
			cancellationToken);

		if (extracted.Length == 0)
			return new RefreshOffersResult([]);

		var extractedAt = DateTime.UtcNow;

		var offers = await transaction
			.WithSettingsIfIdle(new TransactionalAttribute())
			.ExecuteAsync(
				(context, token) =>
				{
					var refreshService = context.GetRequiredService<IOfferRefreshService>();

					return request.StorageCode is { } storageCode
						? refreshService.ApplyExtractedOffersAsync(
							extractedAt,
							request.ProductId,
							storageCode,
							extracted,
							token)
						: refreshService.ApplyCompetitorOffersAsync(
							extractedAt,
							request.ProductId,
							extracted,
							token);
				},
				CancellationToken.None);

		return new RefreshOffersResult(offers);
	}

	private async Task EnqueueIfNeededAsync(
		RefreshOffersCommand request,
		MarketSourceRoles roles,
		CancellationToken cancellationToken)
	{
		if (!await extractorService.NeedsRefresh(
				roles,
				request.StorageCode,
				request.ProductId,
				cancellationToken))
			return;

		var job = jobProvider.Create(
			new OffersRefreshState
			{
				ProductId = request.ProductId, StorageCode = request.StorageCode
			});

		await jobService.TryEnqueueJobsAsync([job], cancellationToken);
	}
}
