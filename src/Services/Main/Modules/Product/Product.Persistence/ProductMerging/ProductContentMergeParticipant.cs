using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductContentMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 13;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductContent>()
			.CountAsync(x => x.ParentProductId == sourceId || x.ChildProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var contents = context.Set<ProductContent>();

		await contents
			.Where(x => x.ParentProductId == targetId)
			.Where(x => contents.Any(s => s.ParentProductId == sourceId && s.ChildProductId == x.ChildProductId))
			.ExecuteUpdateAsync(
				s => s.SetProperty(
					x => x.Quantity,
					x => x.Quantity +
						contents
							.Where(c => c.ParentProductId == sourceId && c.ChildProductId == x.ChildProductId)
							.Select(c => c.Quantity)
							.First()),
				cancellationToken);

		await contents
			.Where(x => x.ParentProductId == sourceId && x.ChildProductId != targetId)
			.Where(x => !contents.Any(t => t.ParentProductId == targetId && t.ChildProductId == x.ChildProductId))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ParentProductId, targetId), cancellationToken);

		await contents
			.Where(x => x.ChildProductId == targetId)
			.Where(x => contents.Any(s => s.ChildProductId == sourceId && s.ParentProductId == x.ParentProductId))
			.ExecuteUpdateAsync(
				s => s.SetProperty(
					x => x.Quantity,
					x => x.Quantity +
						contents
							.Where(c => c.ChildProductId == sourceId && c.ParentProductId == x.ParentProductId)
							.Select(c => c.Quantity)
							.First()),
				cancellationToken);

		await contents
			.Where(x => x.ChildProductId == sourceId && x.ParentProductId != targetId)
			.Where(x => !contents.Any(t => t.ChildProductId == targetId && t.ParentProductId == x.ParentProductId))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ChildProductId, targetId), cancellationToken);

		await contents
			.Where(x => x.ParentProductId == sourceId || x.ChildProductId == sourceId)
			.ExecuteDeleteAsync(cancellationToken);
	}
}
