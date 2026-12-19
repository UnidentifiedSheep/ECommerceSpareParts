using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.History;
using Application.Common.Interfaces.Repositories;
using Application.Common.Models;
using Application.Common.Models.History;
using Domain.Keys;
using Main.Entities.Order.Exceptions;
using Main.Modules.Order.Application.Orders.Extensions;
using Microsoft.EntityFrameworkCore;
using Security.Core.Interfaces;

namespace Main.Modules.Order.Application.Queries.Orders;

public sealed record GetOrderActivityQuery(Guid OrderId, Pagination Pagination) : IQuery<GetOrderActivityResult>;

public sealed record GetOrderActivityResult(IReadOnlyList<HistoryActivityDto> Activities);

public sealed class GetOrderActivityHandler(
	IReadRepository<Entities.Order.Order.Order, Guid> orders,
	IEntityHistoryReader history,
	IHistoryActivityRenderer renderer,
	IUserContext userContext) : IQueryHandler<GetOrderActivityQuery, GetOrderActivityResult>
{
	public async Task<GetOrderActivityResult> Handle(GetOrderActivityQuery request, CancellationToken cancellationToken)
	{
		if (!await orders.Query.WhereReadableBy(userContext).AnyAsync(order => order.Id == request.OrderId, cancellationToken))
			throw new OrderNotFoundException(request.OrderId);

		var records = await history.GetActivitiesAsync(
			nameof(Entities.Order.Order.Order),
			EntityKey.Format(request.OrderId),
			request.Pagination,
			cancellationToken);

		return new GetOrderActivityResult(await renderer.RenderAsync(records, cancellationToken));
	}
}
