using Main.Entities.Product.Product;
using Main.Entities.Product.Product.Enrichment;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 10;

	public async Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> await context.Set<ProductEan>().CountAsync(x => x.ProductId == sourceId, cancellationToken) +
			await context.Set<ProductImage>().CountAsync(x => x.ProductId == sourceId, cancellationToken) +
			await context.Set<ProductCross>()
				.CountAsync(x => x.LeftProductId == sourceId || x.RightProductId == sourceId, cancellationToken) +
			await context.Set<ProductContent>()
				.CountAsync(x => x.ParentProductId == sourceId || x.ChildProductId == sourceId, cancellationToken) +
			await context.Set<CatalogueCandidate>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		await MergeEansAsync(sourceId, targetId, cancellationToken);
		await MergeImagesAsync(sourceId, targetId, cancellationToken);
		await MergeCrossesAsync(sourceId, targetId, cancellationToken);
		await MergeContentsAsync(sourceId, targetId, cancellationToken);
		await MergeCatalogueCandidatesAsync(sourceId, targetId, cancellationToken);
	}

	private async Task MergeEansAsync(int sourceId, int targetId, CancellationToken cancellationToken)
	{
		var eans = context.Set<ProductEan>();

		await eans
			.Where(x => x.ProductId == sourceId)
			.Where(x => !eans.Any(t => t.ProductId == targetId && t.Ean == x.Ean))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await eans.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}

	private Task MergeImagesAsync(int sourceId, int targetId, CancellationToken cancellationToken)
	{
		var images = context.Set<ProductImage>();

		return images
			.Where(x => x.ProductId == sourceId)
			.Where(x => x.StorageETag == null ||
				!images.Any(t => t.ProductId == targetId && t.StorageETag == x.StorageETag))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
	}

	private async Task MergeCrossesAsync(int sourceId, int targetId, CancellationToken cancellationToken)
	{
		var crosses = context.Set<ProductCross>();

		await crosses
			.Where(x => x.LeftProductId == sourceId && x.RightProductId != targetId)
			.Where(x => !crosses.Any(t =>
				t.LeftProductId == (x.RightProductId < targetId ? x.RightProductId : targetId) &&
				t.RightProductId == (x.RightProductId < targetId ? targetId : x.RightProductId)))
			.ExecuteUpdateAsync(
				s => s
					.SetProperty(
						x => x.LeftProductId,
						x => x.RightProductId < targetId ? x.RightProductId : targetId)
					.SetProperty(
						x => x.RightProductId,
						x => x.RightProductId < targetId ? targetId : x.RightProductId),
				cancellationToken);

		await crosses
			.Where(x => x.RightProductId == sourceId && x.LeftProductId != targetId)
			.Where(x => !crosses.Any(t =>
				t.LeftProductId == (x.LeftProductId < targetId ? x.LeftProductId : targetId) &&
				t.RightProductId == (x.LeftProductId < targetId ? targetId : x.LeftProductId)))
			.ExecuteUpdateAsync(
				s => s
					.SetProperty(
						x => x.LeftProductId,
						x => x.LeftProductId < targetId ? x.LeftProductId : targetId)
					.SetProperty(
						x => x.RightProductId,
						x => x.LeftProductId < targetId ? targetId : x.LeftProductId),
				cancellationToken);

		await crosses
			.Where(x => x.LeftProductId == sourceId || x.RightProductId == sourceId)
			.ExecuteDeleteAsync(cancellationToken);
	}

	private async Task MergeContentsAsync(int sourceId, int targetId, CancellationToken cancellationToken)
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

	private async Task MergeCatalogueCandidatesAsync(
		int sourceId,
		int targetId,
		CancellationToken cancellationToken)
	{
		var candidates = context.Set<CatalogueCandidate>();

		if (await candidates.AnyAsync(x => x.ProductId == targetId, cancellationToken))
			await candidates
				.Where(x => x.ProductId == sourceId)
				.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, (int?)null), cancellationToken);
		else
			await candidates
				.Where(x => x.ProductId == sourceId)
				.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
	}
}
