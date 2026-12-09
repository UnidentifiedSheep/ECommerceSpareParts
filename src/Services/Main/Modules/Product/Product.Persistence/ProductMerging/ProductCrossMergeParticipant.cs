using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class ProductCrossMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 12;

	public string SystemName => "crosses";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantCrossesMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<ProductCross>()
			.CountAsync(x => x.LeftProductId == sourceId || x.RightProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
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
}
