using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Cart.Persistence.ProductMerging;

public sealed class CartProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 60;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<Entities.Cart.Cart.Cart>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var carts = context.Set<Entities.Cart.Cart.Cart>();

		await carts
			.Where(x => x.ProductId == targetId)
			.Where(x => carts.Any(s => s.ProductId == sourceId && s.UserId == x.UserId))
			.ExecuteUpdateAsync(
				s => s.SetProperty(
					x => x.Count,
					x => x.Count +
						carts
							.Where(c => c.ProductId == sourceId && c.UserId == x.UserId)
							.Select(c => c.Count)
							.First()),
				cancellationToken);

		await carts
			.Where(x => x.ProductId == sourceId)
			.Where(x => !carts.Any(t => t.ProductId == targetId && t.UserId == x.UserId))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await carts.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
