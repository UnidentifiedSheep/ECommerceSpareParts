using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Main.Modules.Product.Abstractions.Models.ProductMerge;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductDimensionsMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 16;

	public string SystemName => "dimensions";

	public ILocalizableMessage Label => ProductMergeParticipantDimensionsMessage.Instance;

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

	public async Task ApplyPreviewAsync(ProductMergePreview preview, CancellationToken cancellationToken = default)
	{
		var ids = new[] { preview.SourceId, preview.TargetId };
		var sizes = await context.Set<ProductSize>()
			.Where(x => ids.Contains(x.ProductId))
			.ToListAsync(cancellationToken);
		var weights = await context.Set<ProductWeight>()
			.Where(x => ids.Contains(x.ProductId))
			.ToListAsync(cancellationToken);

		var targetSize = sizes.FirstOrDefault(x => x.ProductId == preview.TargetId);
		var sourceSize = sizes.FirstOrDefault(x => x.ProductId == preview.SourceId);
		if (targetSize is not null && sourceSize is not null)
			preview.Warnings.Add(ProductMergeWarningSourceSizeIgnoredMessage.Instance);

		var targetWeight = weights.FirstOrDefault(x => x.ProductId == preview.TargetId);
		var sourceWeight = weights.FirstOrDefault(x => x.ProductId == preview.SourceId);
		if (targetWeight is not null && sourceWeight is not null)
			preview.Warnings.Add(ProductMergeWarningSourceWeightIgnoredMessage.Instance);

		preview.Size = (targetSize ?? sourceSize) is { } size
			? new ProductSizeDto
			{
				ProductId = preview.TargetId,
				Length = size.Length,
				Width = size.Width,
				Height = size.Height,
				Unit = size.Unit,
				VolumeM3 = size.VolumeM3
			}
			: null;
		preview.Weight = (targetWeight ?? sourceWeight) is { } weight
			? new ProductWeightDto
			{
				ProductId = preview.TargetId,
				Weight = weight.Weight,
				Unit = weight.Unit
			}
			: null;
	}
}
