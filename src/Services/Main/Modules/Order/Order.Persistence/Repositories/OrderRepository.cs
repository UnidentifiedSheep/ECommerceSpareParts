using Main.Modules.Order.Application.Interfaces.Persistence;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repository;
using QueryExtensions = Persistence.Interfaces.IQueryableExtensions;

namespace Main.Modules.Order.Persistence.Repositories;

public class OrderRepository(UnifiedDbContext context, QueryExtensions extensions)
	: LinqRepositoryBase<UnifiedDbContext, Entities.Order.Order.Order, Guid>(context, extensions),
		IOrderRepository
{
	public Task<Entities.Order.Order.Order?> GetForUpdateAsync(
		Guid id,
		CancellationToken cancellationToken = default)
		=> OrdersForUpdate().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

	public async Task<IReadOnlyList<Entities.Order.Order.Order>> ListForUpdateAsync(
		IReadOnlyCollection<Guid> ids,
		CancellationToken cancellationToken = default)
		=> await OrdersForUpdate()
			.Where(order => ids.Contains(order.Id))
			.OrderBy(order => order.Id)
			.ToListAsync(cancellationToken);

	private IQueryable<Entities.Order.Order.Order> OrdersForUpdate()
		=> QueryableExtensions.ForUpdate(Context.Set<Entities.Order.Order.Order>().AsQueryable())
			.Include(order => order.Items)
			.ThenInclude(item => item.Fulfillments)
			.AsSplitQuery();
}
