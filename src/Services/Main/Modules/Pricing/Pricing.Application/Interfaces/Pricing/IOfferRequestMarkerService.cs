using MarketSources.Models;


namespace Pricing.Application.Interfaces.Pricing;

public interface IOfferRequestMarkerService
{
	Task<bool> HasAnyMarkerAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode,
		CancellationToken token = default);

	Task<IReadOnlySet<MarketSourceKey>> GetMarkedSourcesAsync(
		IReadOnlyCollection<MarketSourceKey> sources,
		int productId,
		string? storageCode,
		CancellationToken token = default);

	Task MarkAsOkAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode,
		CancellationToken token = default);

	Task MarkAsOkAsync(
		IEnumerable<int> productId,
		MarketSourceKey source,
		string? storageCode,
		CancellationToken token);

	Task MarkAsFailedAsync(
		MarketSourceKey source,
		int productId,
		string? storageCode);
}
