using HotChocolate;
using Main.Modules.Order.Application.Commands.Orders.IssueOrders;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Sale.Abstractions.Models;

namespace Main.Api.GraphQl.Types.Inputs.Order;

[GraphQLName("IssueOrdersInput")]
public sealed record GqlIssueOrdersInput
{
	[GraphQLName("organizationId")]
	public required Guid OrganizationId { get; init; }

	[GraphQLName("buyerUserId")]
	public required Guid BuyerUserId { get; init; }

	[GraphQLName("storageCode")]
	public required string StorageCode { get; init; }

	[GraphQLName("saleDateTime")]
	public required DateTime SaleDateTime { get; init; }

	[GraphQLName("orders")]
	public required IReadOnlyList<GqlIssueOrderInput> Orders { get; init; }

	[GraphQLName("extraLines")]
	public IReadOnlyList<GqlIssueExtraLineInput>? ExtraLines { get; init; }

	[GraphQLName("comment")]
	public string? Comment { get; init; }

	[GraphQLName("payedSum")]
	public decimal? PayedSum { get; init; }

	[GraphQLName("forcePayment")]
	public bool? ForcePayment { get; init; }

	public IssueOrdersCommand ToCommand()
		=> new(
			OrganizationId,
			BuyerUserId,
			StorageCode,
			SaleDateTime,
			Orders.Select(order => order.ToDto()).ToArray(),
			ExtraLines?.Select(line => line.ToDto()).ToArray() ?? [],
			Comment,
			PayedSum,
			ForcePayment ?? false);
}

[GraphQLName("IssueOrderInput")]
public sealed record GqlIssueOrderInput
{
	[GraphQLName("orderId")]
	public required Guid OrderId { get; init; }

	[GraphQLName("rowVersion")]
	public required uint RowVersion { get; init; }

	[GraphQLName("items")]
	public required IReadOnlyList<GqlIssueOrderItemInput> Items { get; init; }

	public IssueOrderDto ToDto()
		=> new() { OrderId = OrderId, RowVersion = RowVersion, Items = Items.Select(item => item.ToDto()).ToArray() };
}

[GraphQLName("IssueOrderItemInput")]
public sealed record GqlIssueOrderItemInput
{
	[GraphQLName("orderItemId")]
	public required int OrderItemId { get; init; }

	[GraphQLName("quantity")]
	public required int Quantity { get; init; }

	[GraphQLName("comment")]
	public string? Comment { get; init; }

	public IssueOrderItemDto ToDto() => new() { OrderItemId = OrderItemId, Quantity = Quantity, Comment = Comment };
}

[GraphQLName("IssueExtraLineInput")]
public sealed record GqlIssueExtraLineInput
{
	[GraphQLName("productId")]
	public required int ProductId { get; init; }

	[GraphQLName("count")]
	public required int Count { get; init; }

	[GraphQLName("originalPrice")]
	public required decimal OriginalPrice { get; init; }

	[GraphQLName("discountedPrice")]
	public required decimal DiscountedPrice { get; init; }

	[GraphQLName("comment")]
	public string? Comment { get; init; }

	public NewSaleContentDto ToDto()
		=> new()
		{
			ProductId = ProductId, Count = Count, OriginalPrice = OriginalPrice, DiscountedPrice = DiscountedPrice,
			Comment = Comment
		};
}
