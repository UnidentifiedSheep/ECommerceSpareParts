using Locan.Core.Interfaces;
using Main.Entities;
using Main.Entities.Order.Order;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.Order.Persistence.ProductMerging;

public sealed class OrderProductMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 22;

	public string SystemName => "orders";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantOrdersMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<OrderItem>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
		=> context.Set<OrderItem>()
			.Where(x => x.ProductId == sourceId)
			.ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ProductId, targetId), cancellationToken);
}
