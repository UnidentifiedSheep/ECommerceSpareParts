using MarketSources.Models;


namespace Main.Modules.Product.Abstractions;

public interface IProductReferenceResolver
{
	Task<IReadOnlyList<ResolvedProductReference>> ResolveAsync(
		IReadOnlyCollection<ProductReference> references,
		CancellationToken cancellationToken = default);

	Task<IReadOnlyList<MarketSourceProductReference>> GetMarketSourceReferencesAsync(
		IReadOnlyCollection<int> productIds,
		IReadOnlyCollection<MarketSourceKey> sources,
		CancellationToken cancellationToken = default);
}

public sealed record ProductReference(string Sku, string ProducerName, MarketSourceKey? Source);

public sealed record ResolvedProductReference(
	int? ProducerId,
	int? ProductId,
	string Sku,
	string ProducerName,
	MarketSourceKey? Source);

public sealed record MarketSourceProductReference(
	int ProductId,
	MarketSourceKey Source,
	string Sku,
	string SourceProducerName,
	bool IsMapped);
