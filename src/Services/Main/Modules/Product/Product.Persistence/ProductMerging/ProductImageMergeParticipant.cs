using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Persistence.Context;
using S3.Core.Options;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductImageMergeParticipant(UnifiedDbContext context, IOptions<S3BucketsOptions> buckets)
	: IProductMergeParticipant
{
	public int Order => 11;

	public string SystemName => "images";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantImagesMessage.Instance;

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

	public async Task ApplyPreviewAsync(ProductMergePreviewDto preview, CancellationToken cancellationToken = default)
	{
		var ids = new[] { preview.SourceId, preview.TargetId };
		var images = await context.Set<ProductImage>()
			.Where(x => ids.Contains(x.ProductId))
			.Select(x => new { x.ProductId, x.StorageKey, x.StorageETag })
			.ToListAsync(cancellationToken);

		var targetImages = images.Where(x => x.ProductId == preview.TargetId).ToList();
		var targetETags = targetImages
			.Where(x => x.StorageETag != null)
			.Select(x => x.StorageETag!)
			.ToHashSet(StringComparer.Ordinal);
		var movedImages = images
			.Where(x => x.ProductId == preview.SourceId)
			.Where(x => x.StorageETag == null || !targetETags.Contains(x.StorageETag));

		var imagesBaseUrl = buckets.Value.Images.PublicBaseUrl.TrimEnd('/') + "/";
		preview.Images = targetImages.Concat(movedImages).Select(x => imagesBaseUrl + x.StorageKey).ToList();
	}
}
