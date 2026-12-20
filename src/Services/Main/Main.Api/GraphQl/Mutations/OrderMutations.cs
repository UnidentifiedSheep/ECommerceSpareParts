using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using Main.Api.GraphQl.Types.Inputs.Order;
using Main.Api.GraphQl.Types.Order;
using Main.Api.GraphQl.Types.Sale;
using Main.Entities.Order.Enums.Orders;
using Main.Modules.Order.Application.Commands.Orders.ChangeOrderStatus;
using Main.Modules.Order.Application.Commands.Orders.UpsertOrder;
using MediatR;
using Security.Core.Interfaces;

namespace Main.Api.GraphQl.Mutations;

public sealed class OrderMutations
{
	[GraphQLName("upsert")]
	[RequireAllPermissions(PermissionCodes.ORDERS_EDIT)]
	public async Task<GqlOrder> UpsertAsync(
		GqlUpsertOrderInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new UpsertOrderCommand(input.ToDto()),
			cancellationToken);

		return new GqlOrder(result.OrderId);
	}

	[GraphQLName("issue")]
	[RequireAllPermissions(PermissionCodes.ORDERS_EDIT, PermissionCodes.SALES_CREATE)]
	public async Task<GqlSale> IssueAsync(
		GqlIssueOrdersInput input,
		ISender sender,
		CancellationToken cancellationToken)
		=> new((await sender.Send(input.ToCommand(), cancellationToken)).SaleId);

	[GraphQLName("confirm")]
	[RequireAllPermissions(PermissionCodes.ORDERS_CONFIRM)]
	public async Task<GqlOrder> ConfirmAsync(
		GqlChangeOrderStatusInput input,
		ISender sender,
		IUserContext userContext,
		CancellationToken cancellationToken)
	{
		await sender.Send(
			new ChangeOrderStatusCommand(
				input.OrderId,
				userContext.UserId,
				OrderStatus.Confirmed,
				input.RowVersion),
			cancellationToken);

		return new GqlOrder(input.OrderId);
	}

	[GraphQLName("cancel")]
	[RequireAllPermissions(PermissionCodes.ORDERS_CANCEL)]
	public async Task<GqlOrder> CancelAsync(
		GqlChangeOrderStatusInput input,
		ISender sender,
		IUserContext userContext,
		CancellationToken cancellationToken)
	{
		await sender.Send(
			new ChangeOrderStatusCommand(
				input.OrderId,
				userContext.UserId,
				OrderStatus.Cancelled,
				input.RowVersion),
			cancellationToken);
		return new GqlOrder(input.OrderId);
	}
}
