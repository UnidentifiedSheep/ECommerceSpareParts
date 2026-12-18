using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Orders.Extensions;
using Microsoft.EntityFrameworkCore;
using Security.Core.Interfaces;

namespace Main.Modules.Order.Application.Queries.Orders;

public sealed record GetOrderFulfillmentsByOrderItemIdsQuery : IQuery<GetOrderFulfillmentsByOrderItemIdsResult>
{
	public GetOrderFulfillmentsByOrderItemIdsQuery(IEnumerable<int> ids) => Ids = ids.Distinct().ToArray();

	public IReadOnlyList<int> Ids { get; }
}

public sealed record GetOrderFulfillmentsByOrderItemIdsResult(
	IReadOnlyDictionary<int, IReadOnlyList<OrderFulfillmentDto>> Fulfillments);

public sealed class GetOrderFulfillmentsByOrderItemIdsHandler(
	IReadRepository<OrderItem, int> items,
	IReadRepository<Entities.Order.Order.Order, Guid> orders,
	IUserContext userContext)
	: IQueryHandler<GetOrderFulfillmentsByOrderItemIdsQuery, GetOrderFulfillmentsByOrderItemIdsResult>
{
	public async Task<GetOrderFulfillmentsByOrderItemIdsResult> Handle(
		GetOrderFulfillmentsByOrderItemIdsQuery request,
		CancellationToken cancellationToken)
	{
		if (request.Ids.Count == 0)
			return new GetOrderFulfillmentsByOrderItemIdsResult(
				new Dictionary<int, IReadOnlyList<OrderFulfillmentDto>>());

		var readableOrderIds = orders.Query.WhereReadableBy(userContext).Select(order => order.Id);

		var fulfillments = await items.Query
			.Where(item => request.Ids.Contains(item.Id) && readableOrderIds.Contains(item.OrderId))
			.SelectMany(item => item.Fulfillments)
			.OrderBy(fulfillment => fulfillment.SaleContentId)
			.Select(fulfillment => new OrderFulfillmentDto
			{
				OrderItemId = fulfillment.OrderItemId,
				SaleContentId = fulfillment.SaleContentId,
				Quantity = fulfillment.Quantity
			})
			.ToListAsync(cancellationToken);

		var byItem = fulfillments
			.GroupBy(fulfillment => fulfillment.OrderItemId)
			.ToDictionary(
				group => group.Key,
				IReadOnlyList<OrderFulfillmentDto> (group) => group.ToArray());

		return new GetOrderFulfillmentsByOrderItemIdsResult(byItem);
	}
}
