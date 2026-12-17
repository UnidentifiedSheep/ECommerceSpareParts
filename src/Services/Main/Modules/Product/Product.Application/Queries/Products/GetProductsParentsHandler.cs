using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using LinqKit;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Dtos.Product;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.Products;

public record GetProductsParentsQuery : IQuery<GetProductsParentsResult>
{
	public GetProductsParentsQuery(IEnumerable<int> ids) => Ids = ids.Distinct().ToList();

	public IReadOnlyList<int> Ids { get; }
}

public record GetProductsParentsResult(Dictionary<int, List<ProductLinkDto>> Parents);

public class GetProductsParentsHandler(
	IReadRepository<ProductContent, (int, int)> repository,
	IProjectionProvider<Entities.Product.Product.Product, ProductDto> productProjection)
	: IQueryHandler<GetProductsParentsQuery, GetProductsParentsResult>
{
	public async Task<GetProductsParentsResult> Handle(
		GetProductsParentsQuery request,
		CancellationToken cancellationToken)
	{
		var productToDto = productProjection.Projection;

		var result = (await repository
				.Query
				.Where(x => request.Ids.Contains(x.ChildProductId))
				.AsExpandable()
				.Select(x => new
				{
					ChildId = x.ChildProductId,
					Dto = new ProductLinkDto
					{
						Quantity = x.Quantity, Product = productToDto.Invoke(x.ParentProduct)
					}
				})
				.ToListAsync(cancellationToken))
			.GroupBy(x => x.ChildId, x => x.Dto)
			.ToDictionary(x => x.Key, x => x.ToList());

		return new GetProductsParentsResult(result);
	}
}
