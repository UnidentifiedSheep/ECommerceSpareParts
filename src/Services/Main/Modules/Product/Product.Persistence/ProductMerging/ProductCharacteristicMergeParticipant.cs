using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductCharacteristicMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 15;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductCharacteristic>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var characteristics = context.Set<ProductCharacteristic>();

		await characteristics
			.Where(x => x.ProductId == sourceId)
			.Where(x => !characteristics.Any(t => t.ProductId == targetId && t.CharacteristicId == x.CharacteristicId))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await characteristics.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
