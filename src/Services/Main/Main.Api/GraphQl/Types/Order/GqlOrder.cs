using GraphQL.Common.Types;
using HotChocolate;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.History;
using Main.Api.GraphQl.Types.Organization;
using Main.Api.GraphQl.Types.User;
using Main.Entities.Currency;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Exceptions;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Queries.Orders.GetOrderHistory;
using MediatR;

namespace Main.Api.GraphQl.Types.Order;

[GraphQLName("Order")]
public sealed record GqlOrder
{
	private readonly OrderDto? _dto;

	public GqlOrder(Guid id) => Id = id;

	public GqlOrder(OrderDto order) : this(order.Id) => _dto = order;

	[GraphQLName("id")]
	public Guid Id { get; }

	[GraphQLName("organization")]
	public async Task<GqlOrganization> GetOrganizationAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> new((await GetOrderAsync(loader, cancellationToken)).OrganizationId);

	[GraphQLName("user")]
	public async Task<GqlUser?> GetUserAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).UserId is { } id ? new GqlUser(id) : null;

	[GraphQLName("currency")]
	public async Task<GqlCurrency> GetCurrencyAsync(
		IOrderByIdDataLoader loader,
		ICurrencyByIdDataLoader currencyLoader,
		CancellationToken cancellationToken)
	{
		var currencyId = (await GetOrderAsync(loader, cancellationToken)).CurrencyId;
		return new GqlCurrency(
			await currencyLoader.LoadAsync(currencyId, cancellationToken)
			?? throw new CurrencyNotFoundException(currencyId));
	}

	[GraphQLName("storage")]
	public async Task<GqlStorage?> GetStorageAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).StorageCode is { } code ? new GqlStorage(code) : null;

	[GraphQLName("source")]
	public async Task<OrderSource> GetSourceAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).Source;

	[GraphQLName("status")]
	public async Task<OrderStatus> GetStatusAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).Status;

	[GraphQLName("fulfillmentStatus")]
	public async Task<OrderFulfillmentStatus> GetFulfillmentStatusAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).FulfillmentStatus;

	[GraphQLName("confirmedBy")]
	public async Task<GqlUser?> GetConfirmedByAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).ConfirmedByUserId is { } id
			? new GqlUser(id)
			: null;

	[GraphQLName("confirmedAt")]
	public async Task<DateTime?> GetConfirmedAtAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).ConfirmedAt;

	[GraphQLName("createdAt")]
	public async Task<DateTime> GetCreatedAtAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).CreatedAt;

	[GraphQLName("updatedAt")]
	public async Task<DateTime> GetUpdatedAtAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).UpdatedAt;

	[GraphQLName("rowVersion")]
	public async Task<uint> GetRowVersionAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetOrderAsync(loader, cancellationToken)).RowVersion;

	[GraphQLName("items")]
	public async Task<IReadOnlyList<GqlOrderItem>> GetItemsAsync(
		IOrderItemsByOrderIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(Id, cancellationToken) ?? [])
			.Select(item => new GqlOrderItem(item))
			.ToArray();

	[GraphQLName("history")]
	public async Task<IReadOnlyList<GqlHistoryChangeSet>> GetHistoryAsync(
		GqlPagination pagination,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetOrderHistoryQuery(Id, pagination), cancellationToken))
			.ChangeSets
			.Select(changeSet => new GqlHistoryChangeSet(changeSet))
			.ToArray();

	private async Task<OrderDto> GetOrderAsync(
		IOrderByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> _dto ?? await loader.LoadAsync(Id, cancellationToken)
			?? throw new OrderNotFoundException(Id);
}
