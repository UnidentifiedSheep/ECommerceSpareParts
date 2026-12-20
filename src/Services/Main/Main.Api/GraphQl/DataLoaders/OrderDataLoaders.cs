using GreenDonut;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Queries.Orders;
using MediatR;

namespace Main.Api.GraphQl.DataLoaders;

public static class OrderDataLoaders
{
	[DataLoader]
	public static async Task<IReadOnlyDictionary<Guid, OrderDto>> GetOrderByIdAsync(
		IReadOnlyList<Guid> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetOrdersByIdsQuery(keys), cancellationToken)).Orders;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<OrderItemDto>>>
		GetOrderItemsByOrderIdAsync(
			IReadOnlyList<Guid> keys,
			ISender sender,
			CancellationToken cancellationToken)
		=> (await sender.Send(new GetOrderItemsByOrderIdsQuery(keys), cancellationToken)).Items;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, IReadOnlyList<OrderFulfillmentDto>>> GetFulfillmentsByItemIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(GetFulfillmentsQuery.ForItems(keys), cancellationToken))
			.Fulfillments
			.GroupBy(fulfillment => fulfillment.OrderItemId)
			.ToDictionary(group => group.Key, IReadOnlyList<OrderFulfillmentDto> (group) => group.ToArray());

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, OrderFulfillmentDto>> GetFulfillmentBySaleContentIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(GetFulfillmentsQuery.ForSaleContents(keys), cancellationToken))
			.Fulfillments
			.ToDictionary(fulfillment => fulfillment.SaleContentId);
}
