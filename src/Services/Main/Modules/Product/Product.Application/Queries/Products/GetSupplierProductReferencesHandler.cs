using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Modules.Product.Application.Dtos.Product.SupplierReferences;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.Products;

public record GetSupplierProductReferencesQuery(IReadOnlyCollection<int> ProductIds, MarketSourceKey Supplier)
	: IQuery<GetSupplierProductReferencesResult>;

public record GetSupplierProductReferencesResult(IReadOnlyList<ResolvedSupplierProductReferenceDto> Products);

public class GetSupplierProductReferencesHandler(
	IReadRepository<Entities.Product.Product.Product, int> repository)
	: IQueryHandler<GetSupplierProductReferencesQuery, GetSupplierProductReferencesResult>
{
	public async Task<GetSupplierProductReferencesResult> Handle(
		GetSupplierProductReferencesQuery request,
		CancellationToken cancellationToken)
	{
		var ids = request.ProductIds.Distinct().ToList();
		if (ids.Count == 0)
			return new GetSupplierProductReferencesResult([]);

		var products = await repository
			.Query
			.Where(p => ids.Contains(p.Id))
			.Select(p => new
			{
				p.Id,
				Sku = p.Sku.NormalizedValue,
				ProducerName = p.Producer.Name,
				MappedName = p.Producer.SupplierMappings
					.Where(m => m.Supplier == request.Supplier)
					.OrderBy(m => m.Id)
					.Select(m => m.Name)
					.FirstOrDefault()
			})
			.ToListAsync(cancellationToken);

		var result = products
			.Select(p => new ResolvedSupplierProductReferenceDto
			{
				ProductId = p.Id,
				Sku = p.Sku,
				SupplierProducerName = p.MappedName ?? p.ProducerName,
				IsMapped = p.MappedName != null
			})
			.ToList();

		return new GetSupplierProductReferencesResult(result);
	}
}
