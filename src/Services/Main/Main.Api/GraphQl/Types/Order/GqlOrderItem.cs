using HotChocolate;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Product;
using Main.Entities.Order.Enums.Orders;
using Main.Modules.Order.Application.Orders.Dtos;

namespace Main.Api.GraphQl.Types.Order;

[GraphQLName("OrderItem")]
public sealed record GqlOrderItem([property: GraphQLIgnore]
	OrderItemDto Dto)
{
	[GraphQLName("id")]
	public int Id => Dto.Id;

	[GraphQLName("order")]
	public GqlOrder Order => new(Dto.OrderId);

	[GraphQLName("product")]
	public GqlProduct Product => new(Dto.ProductId);

	[GraphQLName("count")]
	public int Count => Dto.Count;

	[GraphQLName("unitPrice")]
	public decimal? UnitPrice => Dto.UnitPrice;

	[GraphQLName("discountedPrice")]
	public decimal? DiscountedPrice => Dto.DiscountedPrice;

	[GraphQLName("effectivePrice")]
	public decimal? EffectivePrice => Dto.EffectivePrice;

	[GraphQLName("issuedQuantity")]
	public int IssuedQuantity => Dto.IssuedQuantity;

	[GraphQLName("remainingQuantity")]
	public int RemainingQuantity => Dto.RemainingQuantity;

	[GraphQLName("totalPrice")]
	public decimal? TotalPrice => Dto.TotalPrice;

	[GraphQLName("priceOrigin")]
	public PriceOrigin PriceOrigin => Dto.PriceOrigin;

	[GraphQLName("fulfillments")]
	public async Task<IReadOnlyList<GqlOrderFulfillment>> GetFulfillmentsAsync(
		IFulfillmentsByItemIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(Dto.Id, cancellationToken) ?? [])
			.Select(fulfillment => new GqlOrderFulfillment(fulfillment))
			.ToArray();
}
