using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using MarketSources.Enums;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Entities.Offers;

namespace Pricing.Application.Commands.Pricing;

public record RefreshOffersCommand(int ProductId, string StorageCode, bool ForceRefresh = false)
	: ICommand<RefreshOffersResult>;

public record RefreshOffersResult(IReadOnlyList<PriceOffer> CreatedOffers);

public class RefreshOffersHandler(
	IOfferExtractorService extractorService,
	IApplicationTransaction transaction) : ICommandHandler<RefreshOffersCommand, RefreshOffersResult>
{
	public async Task<RefreshOffersResult> Handle(
		RefreshOffersCommand request,
		CancellationToken cancellationToken)
	{
		var extracted = await extractorService.ExtractOffers(
			MarketSourceRoles.Supplier,
			request.StorageCode,
			request.ProductId,
			cancellationToken);

		var extractedAt = DateTime.UtcNow;

		var offers = await transaction
			.WithSettingsIfIdle(new TransactionalAttribute())
			.ExecuteAsync(
				(context, token) => context
					.GetRequiredService<IOfferRefreshService>()
					.ApplyExtractedOffersAsync(
						extractedAt,
						request.ProductId,
						request.StorageCode,
						extracted,
						token),
				CancellationToken.None);

		return new RefreshOffersResult(offers);
	}
}
