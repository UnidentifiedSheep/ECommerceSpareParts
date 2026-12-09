using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using ProductEntity = Main.Entities.Product.Product.Product;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductCardMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 1;

	public string SystemName => "card";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantCardMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> Task.FromResult(0);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var products = context.Set<ProductEntity>();
		var source = await products.FindAsync([sourceId], cancellationToken) ??
			throw new InvalidOperationException($"Source product {sourceId} was not found.");
		var target = await products.FindAsync([targetId], cancellationToken) ??
			throw new InvalidOperationException($"Target product {targetId} was not found.");

		target.FillMissingFrom(source);

		if (target.PairId is null && source.PairId is { } pairId && pairId != targetId)
		{
			var pair = await products.FindAsync([pairId], cancellationToken) ??
				throw new InvalidOperationException($"Pair product {pairId} was not found.");
			source.Unpair(pair);
			await context.SaveChangesAsync(cancellationToken);
			target.PairWith(pair);
		}

		await context.SaveChangesAsync(cancellationToken);
	}

	public async Task ApplyPreviewAsync(ProductMergePreviewDto preview, CancellationToken cancellationToken = default)
	{
		var ids = new[] { preview.SourceId, preview.TargetId };
		var products = await context.Set<ProductEntity>()
			.AsNoTracking()
			.Where(product => ids.Contains(product.Id))
			.ToListAsync(cancellationToken);
		var source = products.Single(product => product.Id == preview.SourceId);
		var target = products.Single(product => product.Id == preview.TargetId);

		if (source.ProducerId != target.ProducerId)
			preview.Warnings.Add(ProductMergeWarningProducerDiffersMessage.Instance);
		if (source.PackingUnit is { } sourcePackingUnit &&
			target.PackingUnit is { } targetPackingUnit &&
			sourcePackingUnit != targetPackingUnit)
			preview.Warnings.Add(ProductMergeWarningPackingUnitDiffersMessage.Instance);
		if (source.ProductGroupId is { } sourceGroupId &&
			target.ProductGroupId is { } targetGroupId &&
			sourceGroupId != targetGroupId)
			preview.Warnings.Add(ProductMergeWarningProductGroupDiffersMessage.Instance);
		if (source.PairId is { } sourcePairId &&
			target.PairId is not null &&
			sourcePairId != target.Id)
			preview.Warnings.Add(ProductMergeWarningSourcePairWillBeLostMessage.Instance);

		var pairId = target.PairId == source.Id
			? null
			: target.PairId ?? (source.PairId == target.Id ? null : source.PairId);

		target.FillMissingFrom(source);

		preview.Sku = target.Sku.Value;
		preview.Name = target.Name.Value;
		preview.ProducerId = target.ProducerId;
		preview.Description = target.Description;
		preview.Indicator = target.Indicator;
		preview.PackingUnit = target.PackingUnit;
		preview.ProductGroupId = target.ProductGroupId;
		preview.PairId = pairId;
	}
}
