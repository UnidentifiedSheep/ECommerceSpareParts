using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Application.Common.Models;
using Application.Common.Querying;
using Main.Modules.Currency.Abstractions.Interfaces;
using MarketSources.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Dtos.Price;
using Pricing.Application.Extensions;
using Pricing.Entities.Offers;

namespace Pricing.Application.Queries.Pricing;

public record GetCompetitorOffersQuery(
	int ProductId,
	int CurrencyId,
	IReadOnlyCollection<MarketSourceKey> Sources,
	Pagination? Pagination,
	IReadOnlyCollection<SortExpression> SortBy) : IQuery<GetCompetitorOffersResult>;

public record GetCompetitorOffersResult(IReadOnlyList<PriceOfferDto> Offers);

public class GetCompetitorOffersHandler(
	ISender sender,
	IReadRepository<PriceOffer, Guid> repository,
	ICurrencyConverter currencyConverter)
	: IQueryHandler<GetCompetitorOffersQuery, GetCompetitorOffersResult>
{
	public async Task<GetCompetitorOffersResult> Handle(
		GetCompetitorOffersQuery request,
		CancellationToken cancellationToken)
	{
		await sender.Send(new RefreshOffersCommand(request.ProductId, null), cancellationToken);

		var now = DateTime.UtcNow;
		var query = repository
			.Query
			.Where(x => x.ProductId == request.ProductId)
			.Where(x => x.OfferForStorage == null)
			.Where(x => x.ExpiresAt > now);

		if (request.Sources.Count > 0)
			query = query.Where(x => request.Sources.Contains(x.Source));

		var offers = await query
			.SortBy(request.SortBy)
			.ThenBy(x => x.Id)
			.ApplyPagination(request.Pagination)
			.ToListAsync(cancellationToken);

		var result = new List<PriceOfferDto>(offers.Count);

		foreach (var offer in offers)
		{
			var dto = offer.ToDto(
				GetDate(now, offer.DeliveryDays),
				GetDate(now, offer.GuaranteedDeliveryDays));

			result.Add(
				dto with
				{
					PurchasePrice = await currencyConverter.ConvertAsync(
						offer.PurchasePrice,
						offer.CurrencyId,
						request.CurrencyId,
						cancellationToken),
					CurrencyId = request.CurrencyId
				});
		}

		return new GetCompetitorOffersResult(result);
	}

	private static DateTime? GetDate(DateTime now, int? days) => days is { } value ? now.Date.AddDays(value) : null;
}
