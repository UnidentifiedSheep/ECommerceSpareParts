using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductEanMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 10;

	public string SystemName => "eans";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantEansMessage.Instance;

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

	public async Task ApplyPreviewAsync(ProductMergePreviewDto preview, CancellationToken cancellationToken = default)
	{
		var ids = new[] { preview.SourceId, preview.TargetId };
		var eans = await context.Set<ProductEan>()
			.Where(x => ids.Contains(x.ProductId))
			.Select(x => x.Ean)
			.Distinct()
			.ToListAsync(cancellationToken);

		preview.Eans = eans.Order(StringComparer.Ordinal).ToList();
	}
}
