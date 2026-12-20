using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Order;
using Main.Api.GraphQl.Types.Product;
using Main.Modules.Sale.Application.Dtos.Sale;

namespace Main.Api.GraphQl.Types.Sale;

[GraphQLName("SaleContent")]
public sealed record GqlSaleContent([property: GraphQLIgnore]
	SaleContentDto Content)
{
	[GraphQLName("id")]
	public int Id => Content.Id;

	[GraphQLName("count")]
	public int Count => Content.Count;

	[GraphQLName("originalPrice")]
	public decimal OriginalPrice => Content.OriginalPrice;

	[GraphQLName("totalSum")]
	public decimal TotalSum => Content.TotalSum;

	[GraphQLName("comment")]
	public string? Comment => Content.Comment;

	[GraphQLName("discountedPrice")]
	public decimal DiscountedPrice => Content.DiscountedPrice;

	[GraphQLName("product")]
	public GqlProduct Product => new(Content.ProductId);

	[GraphQLName("sale")]
	public GqlSale Sale => new(Content.SaleId);

	[GraphQLName("details")]
	[RequireAllPermissions(PermissionCodes.SALES_GET)]
	public async Task<IReadOnlyList<GqlSaleContentDetail>> GetDetailsAsync(
		ISaleContentDetailsByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(Id, cancellationToken) ?? [])
			.Select(detail => new GqlSaleContentDetail(detail))
			.ToArray();

	[GraphQLName("orderFulfillment")]
	public async Task<GqlOrderFulfillment?> GetOrderFulfillmentAsync(
		IFulfillmentBySaleContentIdDataLoader loader,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(Id, cancellationToken) is { } fulfillment
			? new GqlOrderFulfillment(fulfillment)
			: null;
}
