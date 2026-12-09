using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Entities.Product.Product.Enrichment;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Product.Persistence.ProductMerging;

public sealed class CatalogueCandidateMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 14;

	public string SystemName => "catalogueCandidates";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantCatalogueCandidatesMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<CatalogueCandidate>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var candidates = context.Set<CatalogueCandidate>();
		int? newProductId = await candidates.AnyAsync(x => x.ProductId == targetId, cancellationToken)
			? null
			: targetId;

		await candidates
			.Where(x => x.ProductId == sourceId)
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, newProductId), cancellationToken);
	}
}
