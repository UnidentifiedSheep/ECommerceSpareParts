using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Integrations.MarketSource.Models;
using Main.Modules.Product.Abstractions;
using MarketSources.Models;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Entities.Offers;

namespace Pricing.Application.Commands.Pricing;

[Transactional]
public record ApplyMarketSourceProductsCommand(
	DateTime DataExtractionTime,
	MarketSourceKey Source,
	string? StorageCode,
	IReadOnlyList<MarketSourceProduct> Products) : ICommand<ApplyMarketSourceProductsResult>;

public record ApplyMarketSourceProductsResult(IReadOnlyList<PriceOffer> CreatedOffers);

public class ApplyMarketSourceProductsHandler(IOfferRefreshService refreshService,
	IProductReferenceResolver referenceResolver)
	: ICommandHandler<ApplyMarketSourceProductsCommand, ApplyMarketSourceProductsResult>
{
	public async Task<ApplyMarketSourceProductsResult> Handle(
		ApplyMarketSourceProductsCommand request,
		CancellationToken cancellationToken)
	{
		var dict = new Dictionary<ProductKey, List<MarketSourcePosition>>();
		var queue = new Queue<MarketSourceProduct>(request.Products);

		if (queue.Count == 0)
			return new ApplyMarketSourceProductsResult([]);

		while (queue.TryDequeue(out var product))
		{
			var key = new ProductKey(product.Brand, product.Number);

			if (!dict.TryAdd(key, product.Positions.ToList()))
				continue;

			foreach (var analogue in product.Analogues)
				queue.Enqueue(analogue);
		}

		var productIds = await ResolveProductIdsAsync(
			request.Source,
			dict,
			cancellationToken);

		var refreshDict = dict
			.Select(x => (
				ProductId: productIds.TryGetValue(x.Key, out var productId) ? productId : (int?)null,
				Positions: (IReadOnlyList<MarketSourcePosition>)x.Value.ToList()))
			.Where(x => x.ProductId != null)
			.GroupBy(x => x.ProductId!.Value)
			.ToDictionary(
				group => group.Key,
				IReadOnlyList<MarketSourcePosition> (group) => group
					.SelectMany(x => x.Positions)
					.DistinctBy(position => position.Id)
					.ToArray());

		var offers = request.StorageCode is { } storageCode
			? await refreshService.RefreshOffersAsync(
				request.DataExtractionTime,
				storageCode,
				request.Source,
				refreshDict,
				cancellationToken)
			: await refreshService.RefreshCompetitorOffersAsync(
				request.DataExtractionTime,
				request.Source,
				refreshDict,
				cancellationToken);

		return new ApplyMarketSourceProductsResult(offers);
	}

	private async Task<Dictionary<ProductKey, int>> ResolveProductIdsAsync(
		MarketSourceKey source,
		Dictionary<ProductKey, List<MarketSourcePosition>> dict,
		CancellationToken cancellationToken)
	{
		var references = dict.Keys
			.Select(key => new ProductReference(
				key.Number,
				key.Brand,
				source))
			.ToArray();
		var resolved = await referenceResolver.ResolveAsync(references, cancellationToken);

		return resolved
			.Where(product => product.Source == source && product.ProductId.HasValue)
			.ToDictionary(
				product => new ProductKey(product.ProducerName, product.Sku),
				product => product.ProductId!.Value);
	}

	private readonly record struct ProductKey(string Brand, string Number);
}
