using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Stock;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Interfaces;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductStockMergeParticipant(UnifiedDbContext context, IQueryableExtensions extensions)
	: IProductMergeParticipant
{
	public int Order => 35;

	public string SystemName => "stocks";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantStocksMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductStock>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var stocks = context.Set<ProductStock>();

		await extensions.ForUpdate(stocks.Where(x => x.ProductId == sourceId || x.ProductId == targetId))
			.OrderBy(x => x.StorageCode)
			.ThenBy(x => x.ProductId)
			.Select(x => x.ProductId)
			.ToListAsync(cancellationToken);

		await stocks
			.Where(x => x.ProductId == targetId)
			.Where(x => stocks.Any(s => s.ProductId == sourceId && s.StorageCode == x.StorageCode))
			.ExecuteUpdateAsync(
				s => s.SetProperty(
					x => x.Quantity,
					x => x.Quantity +
						stocks
							.Where(c => c.ProductId == sourceId && c.StorageCode == x.StorageCode)
							.Select(c => c.Quantity)
							.First()),
				cancellationToken);

		await stocks
			.Where(x => x.ProductId == sourceId)
			.Where(x => !stocks.Any(t => t.ProductId == targetId && t.StorageCode == x.StorageCode))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await stocks.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
