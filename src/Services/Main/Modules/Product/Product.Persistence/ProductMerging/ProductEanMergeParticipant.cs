using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductEanMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 10;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductEan>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var eans = context.Set<ProductEan>();

		await eans
			.Where(x => x.ProductId == sourceId)
			.Where(x => !eans.Any(t => t.ProductId == targetId && t.Ean == x.Ean))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await eans.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
