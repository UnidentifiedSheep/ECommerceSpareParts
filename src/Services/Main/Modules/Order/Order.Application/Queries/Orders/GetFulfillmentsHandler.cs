using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Orders.Extensions;
using Microsoft.EntityFrameworkCore;
using Security.Core.Interfaces;

namespace Main.Modules.Order.Application.Queries.Orders;

public sealed record GetFulfillmentsQuery : IQuery<GetFulfillmentsResult>
{
	private GetFulfillmentsQuery() { }

	public IReadOnlyList<int>? ItemIds { get; private init; }

	public IReadOnlyList<int>? SaleContentIds { get; private init; }

	public static GetFulfillmentsQuery ForItems(IEnumerable<int> ids) => new() { ItemIds = ids.Distinct().ToArray() };

	public static GetFulfillmentsQuery ForSaleContents(IEnumerable<int> ids)
		=> new() { SaleContentIds = ids.Distinct().ToArray() };
}

public sealed record GetFulfillmentsResult(IReadOnlyList<OrderFulfillmentDto> Fulfillments);

public sealed class GetFulfillmentsHandler(
	IReadRepository<OrderItem, int> items,
	IReadRepository<Entities.Order.Order.Order, Guid> orders,
	IProjectionProvider<OrderFulfillment, OrderFulfillmentDto> projection,
	IUserContext userContext)
	: IQueryHandler<GetFulfillmentsQuery, GetFulfillmentsResult>
{
	public async Task<GetFulfillmentsResult> Handle(GetFulfillmentsQuery request, CancellationToken cancellationToken)
	{
		if (request.ItemIds is [] || request.SaleContentIds is [])
			return new GetFulfillmentsResult([]);

		var readableOrderIds = orders.Query.WhereReadableBy(userContext).Select(order => order.Id);
		var fulfillments = items.Query
			.Where(item => readableOrderIds.Contains(item.OrderId))
			.SelectMany(item => item.Fulfillments);

		if (request.ItemIds is { } itemIds)
			fulfillments = fulfillments.Where(fulfillment => itemIds.Contains(fulfillment.OrderItemId));
		if (request.SaleContentIds is { } saleContentIds)
			fulfillments = fulfillments.Where(fulfillment => saleContentIds.Contains(fulfillment.SaleContentId));

		return new GetFulfillmentsResult(
			await fulfillments
				.OrderBy(fulfillment => fulfillment.SaleContentId)
				.Project(projection)
				.ToListAsync(cancellationToken));
	}
}
