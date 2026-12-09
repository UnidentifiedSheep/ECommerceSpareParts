using Locan.Core.Interfaces;
using Main.Entities.Purchase;
using Main.Entities.Purchase.Purchase;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Purchase.Persistence.ProductMerging;

public sealed class PurchaseProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 20;

	public string SystemName => "purchases";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantPurchasesMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<PurchaseContent>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
		=> context.Set<PurchaseContent>()
			.Where(x => x.ProductId == sourceId)
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
}
