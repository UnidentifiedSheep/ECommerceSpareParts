using Application.Common.Interfaces.Repositories;

namespace Main.Modules.Order.Application.Interfaces.Persistence;

public interface IOrderRepository : IRepository<Entities.Order.Order.Order, Guid>
{
	Task<Entities.Order.Order.Order?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<Entities.Order.Order.Order>> ListForUpdateAsync(
		IReadOnlyCollection<Guid> ids,
		CancellationToken cancellationToken = default);
}
