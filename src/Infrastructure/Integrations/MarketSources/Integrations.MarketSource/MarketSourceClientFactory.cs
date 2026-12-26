using Integrations.MarketSource.Interfaces;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace Integrations.MarketSource;

public class MarketSourceClientFactory(
	IEnumerable<IMarketSourceClient> clients,
	INamedObjectRegistry<IMarketSource> marketSources) : IMarketSourceClientFactory
{
	private readonly Dictionary<MarketSourceKey, IMarketSourceClient> _clients =
		clients.ToDictionary(s => s.Source);

	public IMarketSourceClient Create(MarketSourceKey source) => _clients[source];

	public async Task<IReadOnlyList<IMarketSourceClient>> GetAvailableClients(
		MarketSourceRoles roles,
		CancellationToken cancellationToken = default)
	{
		var clients = _clients.Values
			.Where(x => marketSources.GetBySystemName(x.Source).HasAnyRole(roles))
			.ToList();

		var tasks = clients.Select(x => x.CheckConnectionAsync(cancellationToken)).ToList();

		var results = await Task.WhenAll(tasks);

		return clients.Where((_, i) => results[i].CanUse).ToList();
	}
}
