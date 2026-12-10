using Application.Common.Interfaces.Repositories;
using Pricing.Entities.Offers;

namespace Pricing.Application.Interfaces.Persistence;

public interface IPriceOfferDailyStatRepository : IRepository<PriceOfferDailyStat, PriceOfferDailyStatKey>
{
	Task UpsertAsync(
		IReadOnlyCollection<PriceOfferDailyStat> stats,
		CancellationToken cancellationToken = default);
}
