using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductImageMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 11;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductImage>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var images = context.Set<ProductImage>();

		await images
			.Where(x => x.ProductId == sourceId)
			.Where(x => x.StorageETag == null ||
				!images.Any(t => t.ProductId == targetId && t.StorageETag == x.StorageETag))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		var duplicates = await images
			.Where(x => x.ProductId == sourceId)
			.ToListAsync(cancellationToken);
		if (duplicates.Count == 0)
			return;

		context.RemoveRange(duplicates);
		await context.SaveChangesAsync(cancellationToken);
	}
}
