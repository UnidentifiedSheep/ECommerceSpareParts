using Locan.Core.Interfaces;
using Main.Entities.Sale;
using Main.Entities.Sale.Sale;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Sale.Persistence.ProductMerging;

public sealed class SaleProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 21;

	public string SystemName => "sales";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantSalesMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<SaleContent>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
		=> context.Set<SaleContent>()
			.Where(x => x.ProductId == sourceId)
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
}
