using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Models;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Order.Application.Queries.Orders.GetOrderHistory;

public sealed record GetOrderHistoryQuery(Guid OrderId, Pagination Pagination) : IQuery<GetOrderHistoryResult>;

public sealed record GetOrderHistoryResult(IReadOnlyList<HistoryChangeSetReadModel> ChangeSets);

public sealed class GetOrderHistoryHandler(IEntityHistoryQuery history)
	: IQueryHandler<GetOrderHistoryQuery, GetOrderHistoryResult>
{
	public async Task<GetOrderHistoryResult> Handle(GetOrderHistoryQuery request, CancellationToken cancellationToken)
		=> new(await history.ForAggregate<Entities.Order.Order.Order, Guid>(request.OrderId)
			.ChangeSets()
			.ApplyPagination(request.Pagination)
			.ToListAsync(cancellationToken));
}
