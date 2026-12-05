using Main.Modules.Product.Abstractions;
using Persistence.Context;
using ProductEntity = Main.Entities.Product.Product.Product;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductCardMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 1;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> Task.FromResult(0);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var products = context.Set<ProductEntity>();
		var source = await products.FindAsync([sourceId], cancellationToken) ??
			throw new InvalidOperationException($"Source product {sourceId} was not found.");
		var target = await products.FindAsync([targetId], cancellationToken) ??
			throw new InvalidOperationException($"Target product {targetId} was not found.");

		target.FillMissingFrom(source);

		if (target.PairId is null && source.PairId is { } pairId && pairId != targetId)
		{
			var pair = await products.FindAsync([pairId], cancellationToken) ??
				throw new InvalidOperationException($"Pair product {pairId} was not found.");
			source.Unpair(pair);
			await context.SaveChangesAsync(cancellationToken);
			target.PairWith(pair);
		}

		await context.SaveChangesAsync(cancellationToken);
	}
}
