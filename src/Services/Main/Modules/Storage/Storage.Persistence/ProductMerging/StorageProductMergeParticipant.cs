using Locan.Core.Interfaces;
using Main.Entities.Storage;
using Main.Entities.Storage.Storage;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Storage.Persistence.ProductMerging;

public sealed class StorageProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 30;

	public string SystemName => "storageContents";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantStorageContentsMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<StorageContent>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
		=> context.Set<StorageContent>()
			.Where(x => x.ProductId == sourceId)
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);
}
