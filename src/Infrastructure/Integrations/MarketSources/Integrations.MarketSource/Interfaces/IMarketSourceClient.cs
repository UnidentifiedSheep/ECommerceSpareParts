using Integrations.Common;
using Integrations.MarketSource.Models;
using Integrations.MarketSource.Models.Requests;
using MarketSources.Models;

namespace Integrations.MarketSource.Interfaces;

public interface IMarketSourceClient
{
	MarketSourceKey Source { get; }

	Task<Response<IReadOnlyList<MarketSourceProduct>>> GetProductsAsync(
		GetProductsRequest request,
		CancellationToken cancellationToken = default);

	Task<ConnectionCheck> CheckConnectionAsync(CancellationToken cancellationToken = default);
}
