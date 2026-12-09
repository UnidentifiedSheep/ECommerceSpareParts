using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductContentMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 13;

	public string SystemName => "contents";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantContentsMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductContent>()
			.CountAsync(x => x.ParentProductId == sourceId || x.ChildProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var productIds = new[] { sourceId, targetId };
		var contents = await context.Set<ProductContent>()
			.Where(x => productIds.Contains(x.ParentProductId) || productIds.Contains(x.ChildProductId))
			.ToListAsync(cancellationToken);

		var sourceContents = contents
			.Where(x => x.ParentProductId == sourceId || x.ChildProductId == sourceId)
			.ToList();
		if (sourceContents.Count == 0)
			return;

		var keys = contents.Except(sourceContents).Select(x => x.GetId()).ToHashSet();
		var merged = new List<ProductContent>();

		foreach (var content in sourceContents)
		{
			var parentId = content.ParentProductId == sourceId ? targetId : content.ParentProductId;
			var childId = content.ChildProductId == sourceId ? targetId : content.ChildProductId;
			if (parentId != childId && keys.Add((parentId, childId)))
				merged.Add(ProductContent.Create(parentId, childId, content.Quantity));
		}

		context.RemoveRange(sourceContents);
		await context.AddRangeAsync(merged, cancellationToken);
		await context.SaveChangesAsync(cancellationToken);
	}
}
