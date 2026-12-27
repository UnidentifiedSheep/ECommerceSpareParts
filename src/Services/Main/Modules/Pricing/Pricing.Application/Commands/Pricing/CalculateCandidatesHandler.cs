using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NamedObject.Core.Interfaces;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Entities.Offers;

namespace Pricing.Application.Commands.Pricing;

[Transactional]
[AutoSave]
public record CalculateCandidatesCommand(int ProductId, string StorageCode) : ICommand;

public class CalculateCandidatesHandler(
	IReadRepository<PriceOffer, Guid> repository,
	IProductPriceCalculator calculator,
	IPriceCandidateBuilder builder,
	IProductPriceOptionRepository optionsRepository,
	INamedObjectRegistry<IMarketSource> marketSources) : ICommandHandler<CalculateCandidatesCommand>
{
	public async Task<Unit> Handle(CalculateCandidatesCommand request, CancellationToken cancellationToken)
	{
		var now = DateTime.UtcNow;
		var sellableSources = marketSources.All
			.Where(x => x.HasAnyRole(MarketSourceRoles.Supplier | MarketSourceRoles.Own))
			.Select(x => x.Key)
			.ToList();

		var offers = await repository
			.Query
			.Where(x => x.ExpiresAt >= now)
			.Where(x => x.ProductId == request.ProductId)
			.Where(x => x.OfferForStorage == request.StorageCode)
			.Where(x => sellableSources.Contains(x.Source))
			.ToListAsync(cancellationToken);

		var candidates = await builder.Build(
			offers,
			request.StorageCode,
			cancellationToken);

		var calculated = await calculator.CalculateAsync(candidates, cancellationToken);

		var priceOptions = calculated
			.Candidates
			.Select(x => ProductPriceOption.Create(
				x.PriceOfferId,
				calculated.MarkupVersion,
				calculated.AppliersVersion,
				calculated.PricingSettingsVersion,
				x.StorageCode,
				x.Score,
				x.Price,
				x.CurrencyId,
				x.Markup,
				x.DeliveryDays,
				x.GuaranteedDeliveryDays,
				x.DeliveryProbability))
			.ToList();
		await optionsRepository.UpsertAsync(priceOptions, cancellationToken);
		return Unit.Value;
	}
}
