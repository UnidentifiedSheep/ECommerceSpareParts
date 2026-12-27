using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Application.Dtos.Product.References;
using Main.Modules.Product.Application.Queries.Products;
using MarketSources.Models;
using MediatR;

namespace Main.Modules.Product.Application.Services;

public sealed class ProductReferenceResolver(ISender sender) : IProductReferenceResolver
{
	public async Task<IReadOnlyList<ResolvedProductReference>> ResolveAsync(
		IReadOnlyCollection<ProductReference> references,
		CancellationToken cancellationToken = default)
	{
		var result = await sender.Send(
			new ResolveProductReferencesQuery(
				references
					.Select(reference => new ProductReferenceDto
					{
						Sku = reference.Sku, ProducerName = reference.ProducerName,
						Source = reference.Source
					})
					.ToArray()),
			cancellationToken);

		return result.Products
			.Select(product => new ResolvedProductReference(
				product.ProducerId,
				product.ProductId,
				product.Sku,
				product.ProducerName,
				product.Source))
			.ToArray();
	}

	public async Task<IReadOnlyList<MarketSourceProductReference>> GetMarketSourceReferencesAsync(
		IReadOnlyCollection<int> productIds,
		IReadOnlyCollection<MarketSourceKey> sources,
		CancellationToken cancellationToken = default)
	{
		var result = await sender.Send(
			new GetMarketSourceProductReferencesQuery(productIds, sources),
			cancellationToken);

		return result.Products
			.Select(product => new MarketSourceProductReference(
				product.ProductId,
				product.Source,
				product.Sku,
				product.SourceProducerName,
				product.IsMapped))
			.ToArray();
	}
}
