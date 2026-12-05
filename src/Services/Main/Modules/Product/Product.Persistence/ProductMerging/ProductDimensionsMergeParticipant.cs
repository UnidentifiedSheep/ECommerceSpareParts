using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductDimensionsMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 16;

	public async Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> await context.Set<ProductSize>().CountAsync(x => x.ProductId == sourceId, cancellationToken) +
			await context.Set<ProductWeight>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var sizes = context.Set<ProductSize>();
		if (!await sizes.AnyAsync(x => x.ProductId == targetId, cancellationToken))
			await sizes
				.Where(x => x.ProductId == sourceId)
				.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
		await sizes.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);

		var weights = context.Set<ProductWeight>();
		if (!await weights.AnyAsync(x => x.ProductId == targetId, cancellationToken))
			await weights
				.Where(x => x.ProductId == sourceId)
				.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
		await weights.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
