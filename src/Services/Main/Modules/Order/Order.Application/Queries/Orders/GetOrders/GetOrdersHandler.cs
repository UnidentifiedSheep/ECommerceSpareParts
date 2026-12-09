using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Application.Common.Models;
using Application.Common.Querying;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Order;
using Main.Modules.Identity.Abstractions.Interfaces;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Orders.Extensions;
using Main.Modules.Organization.Abstractions;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Security.Core.Interfaces;

namespace Main.Modules.Order.Application.Queries.Orders.GetOrders;

public sealed record GetOrdersQuery(
	RangeModel<DateTime> DateRange,
	Pagination Pagination,
	IReadOnlyCollection<Guid> OrganizationIds,
	IReadOnlyCollection<Guid> UserIds,
	IReadOnlyCollection<int> CurrencyIds,
	IReadOnlyCollection<int> ProductIds,
	IReadOnlyCollection<OrderStatus> Statuses,
	IReadOnlyCollection<OrderFulfillmentStatus> FulfillmentStatuses,
	IReadOnlyCollection<OrderSource> Sources,
	IReadOnlyCollection<SortExpression> SortBy,
	string? SearchTerm) : IQuery<GetOrdersResult>;

public sealed record GetOrdersResult(IReadOnlyList<OrderDto> Orders);

public sealed class GetOrdersHandler(
	IReadRepository<Entities.Order.Order.Order, Guid> repository,
	IReadRepository<OrderItem, int> items,
	IOrganizationSearch organizationSearch,
	IUserSearch userSearch,
	IProductSearch productSearch,
	IProjectionProvider<Entities.Order.Order.Order, OrderDto> projection,
	IUserContext userContext) : IQueryHandler<GetOrdersQuery, GetOrdersResult>
{
	public async Task<GetOrdersResult> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
	{
		var query = repository.Query.WhereReadableBy(userContext);

		if (request.DateRange.Min.HasValue)
			query = query.Where(order => order.CreatedAt >= request.DateRange.Min.Value);
		if (request.DateRange.Max.HasValue)
			query = query.Where(order => order.CreatedAt <= request.DateRange.Max.Value);
		if (request.OrganizationIds.Count > 0)
			query = query.Where(order => request.OrganizationIds.Contains(order.OrganizationId));
		if (request.UserIds.Count > 0)
			query =
				query.Where(order => order.UserId.HasValue && request.UserIds.Contains(order.UserId.Value));
		if (request.CurrencyIds.Count > 0)
			query = query.Where(order => request.CurrencyIds.Contains(order.CurrencyId));
		if (request.ProductIds.Count > 0)
			query = query.Where(order
				=> order.Items.Any(item => !item.IsDeleted && request.ProductIds.Contains(item.ProductId)));
		if (request.Statuses.Count > 0)
			query = query.Where(order => request.Statuses.Contains(order.Status));
		else
			query = query.Where(order => order.Status != OrderStatus.Deleted);
		if (request.FulfillmentStatuses.Count > 0)
			query = query.Where(order => request.FulfillmentStatuses.Contains(order.FulfillmentStatus));
		if (request.Sources.Count > 0)
			query = query.Where(order => request.Sources.Contains(order.Source));
		if (!string.IsNullOrWhiteSpace(request.SearchTerm))
			query = ApplySearchTerm(query, request.SearchTerm);

		var orders = await query.SortBy(request.SortBy)
			.ThenBy(order => order.Id)
			.Project(projection)
			.ApplyPagination(request.Pagination)
			.ToListAsync(cancellationToken);
		return new GetOrdersResult(orders);
	}

	private IQueryable<Entities.Order.Order.Order> ApplySearchTerm(
		IQueryable<Entities.Order.Order.Order> query,
		string searchTerm)
	{
		var matchingOrganizations = organizationSearch.MatchingIds(searchTerm);
		var matchingUsers = userSearch.MatchingIds(searchTerm);
		var matchingProducts = productSearch.MatchingIds(searchTerm);

		var matchingIds = repository.Query
			.Where(order => matchingOrganizations.Contains(order.OrganizationId))
			.Select(order => order.Id)
			.Concat(repository.Query
				.Where(order => order.UserId.HasValue && matchingUsers.Contains(order.UserId.Value))
				.Select(order => order.Id))
			.Concat(items.Query
				.Where(item => !item.IsDeleted && matchingProducts.Contains(item.ProductId))
				.Select(item => item.OrderId));

		if (Guid.TryParse(searchTerm.Trim(), out var id))
			matchingIds = matchingIds.Concat(repository.Query
				.Where(order => order.Id == id)
				.Select(order => order.Id));

		return query.Where(order => matchingIds.Contains(order.Id));
	}
}
