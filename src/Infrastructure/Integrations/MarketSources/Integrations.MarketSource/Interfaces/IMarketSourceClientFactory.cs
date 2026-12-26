using MarketSources.Enums;
using MarketSources.Models;

namespace Integrations.MarketSource.Interfaces;

public interface IMarketSourceClientFactory
{
	IMarketSourceClient Create(MarketSourceKey source);

	Task<IReadOnlyList<IMarketSourceClient>> GetAvailableClients(
		MarketSourceRoles roles,
		CancellationToken cancellationToken = default);
}
