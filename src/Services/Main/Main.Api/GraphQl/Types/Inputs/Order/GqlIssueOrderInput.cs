using HotChocolate;
using Main.Modules.Order.Application.Commands.Orders.IssueOrder;
using Main.Modules.Order.Application.Orders.Dtos;

namespace Main.Api.GraphQl.Types.Inputs.Order;

[GraphQLName("IssueOrderInput")]
public sealed record GqlIssueOrderInput
{
	[GraphQLName("orderId")]
	public required Guid OrderId { get; init; }

	[GraphQLName("rowVersion")]
	public required uint RowVersion { get; init; }

	[GraphQLName("buyerUserId")]
	public required Guid BuyerUserId { get; init; }

	[GraphQLName("storageCode")]
	public string? StorageCode { get; init; }

	[GraphQLName("saleDateTime")]
	public required DateTime SaleDateTime { get; init; }

	[GraphQLName("items")]
	public required IReadOnlyList<GqlIssueOrderItemInput> Items { get; init; }

	[GraphQLName("comment")]
	public string? Comment { get; init; }

	[GraphQLName("payedSum")]
	public decimal? PayedSum { get; init; }

	[GraphQLName("forcePayment")]
	public bool? ForcePayment { get; init; }

	public IssueOrderCommand ToCommand()
		=> new(
			OrderId,
			RowVersion,
			BuyerUserId,
			StorageCode,
			SaleDateTime,
			Items.Select(item => item.ToDto()).ToArray(),
			Comment,
			PayedSum,
			ForcePayment ?? false);
}

[GraphQLName("IssueOrderItemInput")]
public sealed record GqlIssueOrderItemInput
{
	[GraphQLName("orderItemId")]
	public required int OrderItemId { get; init; }

	[GraphQLName("quantity")]
	public required int Quantity { get; init; }

	public IssueOrderItemDto ToDto() => new() { OrderItemId = OrderItemId, Quantity = Quantity };
}
