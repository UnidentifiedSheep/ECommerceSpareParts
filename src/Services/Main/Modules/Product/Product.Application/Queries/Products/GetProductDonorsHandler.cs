using Application.Common.Interfaces.Cqrs;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Interfaces.Persistence;

namespace Main.Modules.Product.Application.Queries.Products;

public record GetProductDonorsQuery(int ProductId) : IQuery<GetProductDonorsResult>;

public record GetProductDonorsResult(IReadOnlyList<ProductDonorLinkDto> Donors);

public class GetProductDonorsHandler(IProductRepository repository)
	: IQueryHandler<GetProductDonorsQuery, GetProductDonorsResult>
{
	public async Task<GetProductDonorsResult> Handle(
		GetProductDonorsQuery request,
		CancellationToken cancellationToken)
		=> new(await repository.GetDonorLinksAsync(request.ProductId, cancellationToken));
}
