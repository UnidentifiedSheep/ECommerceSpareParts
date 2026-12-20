using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Orders.Extensions;
using Microsoft.EntityFrameworkCore;
using Security.Core.Interfaces;

namespace Main.Modules.Order.Application.Queries.Orders.GetOpenOrderItems;

public sealed record GetOpenOrderItemsQuery(
	Guid OrganizationId,
	IReadOnlyCollection<int> ProductIds,
	string? StorageCode) : IQuery<GetOpenOrderItemsResult>;

public sealed record GetOpenOrderItemsResult(IReadOnlyList<OrderItemDto> Items);

public sealed class GetOpenOrderItemsHandler(
	IReadRepository<OrderItem, int> items,
	IReadRepository<Entities.Order.Order.Order, Guid> orders,
	IProjectionProvider<OrderItem, OrderItemDto> projection,
	IUserContext userContext)
	: IQueryHandler<GetOpenOrderItemsQuery, GetOpenOrderItemsResult>
{
	public async Task<GetOpenOrderItemsResult> Handle(GetOpenOrderItemsQuery request, CancellationToken cancellationToken)
	{
		var storageCode = request.StorageCode;
		var readable = orders.Query
			.WhereReadableBy(userContext)
			.Select(order => order.Id);

		var result = await items.Query
			.Where(item => readable.Contains(item.OrderId) &&
				item.Order.OrganizationId == request.OrganizationId &&
				item.Order.Status == OrderStatus.Confirmed &&
				(storageCode == null || item.Order.StorageCode == null || item.Order.StorageCode == storageCode) &&
				request.ProductIds.Contains(item.ProductId) &&
				item.Count > item.Fulfillments.Sum(fulfillment => fulfillment.Quantity))
			.OrderBy(item => item.Order.CreatedAt)
			.ThenBy(item => item.Id)
			.Project(projection)
			.ToListAsync(cancellationToken);

		return new GetOpenOrderItemsResult(result);
	}
}
