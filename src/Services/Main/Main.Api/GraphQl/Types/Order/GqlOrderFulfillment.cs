using HotChocolate;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Sale;
using Main.Entities.Sale.Exceptions;
using Main.Modules.Order.Application.Orders.Dtos;

namespace Main.Api.GraphQl.Types.Order;

[GraphQLName("OrderFulfillment")]
public sealed record GqlOrderFulfillment([property: GraphQLIgnore]
	OrderFulfillmentDto Dto)
{
	[GraphQLName("quantity")]
	public int Quantity => Dto.Quantity;

	[GraphQLName("maxQuantity")]
	public int MaxQuantity => Dto.MaxQuantity;

	[GraphQLName("order")]
	public GqlOrder Order => new(Dto.OrderId);

	[GraphQLName("saleContent")]
	public async Task<GqlSaleContent> GetSaleContentAsync(
		ISaleContentByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> new(await loader.LoadAsync(Dto.SaleContentId, cancellationToken)
			?? throw new SaleContentNotFoundException(Dto.SaleContentId));
}
