using Application.Common.Interfaces.Repositories;
using MarketSources.Models;
using Pricing.Entities.Offers;

namespace Pricing.Application.Interfaces.Persistence;

public interface IPriceOfferRepository : IRepository<PriceOffer, Guid>
{
	Task UpsertOffersAsync(IEnumerable<PriceOffer> offers, CancellationToken cancellationToken = default);

	Task DeleteOffersAsync(
		int productId,
		string? storageCode,
		IEnumerable<MarketSourceKey> sources,
		CancellationToken cancellationToken = default);

	Task DeleteOurWarehouseOffersAsync(
		IEnumerable<string> sourceKeys,
		CancellationToken cancellationToken = default);

	Task DeleteEmptyOurWarehouseOffersAsync(CancellationToken cancellationToken = default);
}
