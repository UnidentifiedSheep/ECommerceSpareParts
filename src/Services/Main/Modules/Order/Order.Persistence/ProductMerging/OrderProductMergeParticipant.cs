using Domain.CommonEnums;
using Domain.Keys;
using Locan.Core.Interfaces;
using Main.Entities;
using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.History;
using Persistence.Interfaces;

namespace Main.Modules.Order.Persistence.ProductMerging;

public sealed class OrderProductMergeParticipant(
	UnifiedDbContext context,
	IEntityHistoryRegistry historyRegistry,
	IEntityHistoryWriter historyWriter) : IProductMergeParticipant
{
	public int Order => 22;

	public string SystemName => "orders";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantOrdersMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<OrderItem>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var moved = await context.Database
			.SqlQuery<MovedOrderItem>(
				$"""
				UPDATE public.order_items SET product_id = {targetId}
				WHERE product_id = {sourceId}
				RETURNING id AS "Id", order_id AS "OrderId"
				""")
			.ToListAsync(cancellationToken);

		if (moved.Count == 0 || !historyRegistry.TryGet(typeof(OrderItem), out var history))
			return;

		var changes = new Dictionary<string, EntityPropertyChange>
		{
			[EntityHistorySerializer.PropertyName(nameof(OrderItem.ProductId))] = new(sourceId, targetId)
		};
		var reason = OrderHistoryReasons.ProductMerged.Create()
			.With("OldProduct", OrderHistorySources.Product, sourceId)
			.With("NewProduct", OrderHistorySources.Product, targetId);

		await historyWriter.WriteAsync(
			moved
				.Select(item => new EntityHistoryEntry(
					history.EntityType,
					EntityKey.Format(item.Id),
					history.AggregateType,
					EntityKey.Format(item.OrderId),
					EntityHistoryOperation.Update,
					changes,
					[reason]))
				.ToArray(),
			cancellationToken);
	}

	private sealed class MovedOrderItem
	{
		public int Id { get; init; }
		public Guid OrderId { get; init; }
	}
}
