using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using MarketSources.Enums;
using MediatR;
using Pricing.Application.Interfaces.Pricing;

namespace Pricing.Application.Commands.Pricing;

public record RefreshCompetitorOffersCommand(int ProductId) : ICommand;

public class RefreshCompetitorOffersHandler(
	IOfferExtractorService extractorService,
	IApplicationTransaction transaction) : ICommandHandler<RefreshCompetitorOffersCommand>
{
	public async Task<Unit> Handle(RefreshCompetitorOffersCommand request, CancellationToken cancellationToken)
	{
		var extracted = await extractorService.ExtractOffers(
			MarketSourceRoles.Competitor,
			null,
			request.ProductId,
			cancellationToken);

		if (extracted.Length == 0)
			return Unit.Value;

		var extractedAt = DateTime.UtcNow;

		await transaction
			.WithSettingsIfIdle(new TransactionalAttribute())
			.ExecuteAsync(
				(context, token) => context
					.GetRequiredService<IOfferRefreshService>()
					.ApplyCompetitorOffersAsync(
						extractedAt,
						request.ProductId,
						extracted,
						token),
				CancellationToken.None);

		return Unit.Value;
	}
}
