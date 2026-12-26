using MarketSources.Models;


namespace Pricing.Application.Interfaces.Pricing;

public interface ISupplierOfferRequestMarkerService
{
	Task<bool> HasAnyMarkerAsync(
		MarketSourceKey supplier,
		int productId,
		string storageCode,
		CancellationToken token = default);

	Task MarkAsOkAsync(
		MarketSourceKey supplier,
		int productId,
		string storageCode,
		CancellationToken token = default);

	Task MarkAsOkAsync(
		IEnumerable<int> productId,
		MarketSourceKey supplier,
		string storageCode,
		CancellationToken token);

	Task MarkAsFailedAsync(
		MarketSourceKey supplier,
		int productId,
		string storageCode);
}
