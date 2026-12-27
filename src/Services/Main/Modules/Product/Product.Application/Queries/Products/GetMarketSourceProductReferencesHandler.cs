using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Modules.Product.Application.Dtos.Product.MarketSourceReferences;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.Products;

public record GetMarketSourceProductReferencesQuery(IReadOnlyCollection<int> ProductIds, MarketSourceKey Source)
	: IQuery<GetMarketSourceProductReferencesResult>;

public record GetMarketSourceProductReferencesResult(IReadOnlyList<ResolvedMarketSourceProductReferenceDto> Products);

public class GetMarketSourceProductReferencesHandler(
	IReadRepository<Entities.Product.Product.Product, int> repository)
	: IQueryHandler<GetMarketSourceProductReferencesQuery, GetMarketSourceProductReferencesResult>
{
	public async Task<GetMarketSourceProductReferencesResult> Handle(
		GetMarketSourceProductReferencesQuery request,
		CancellationToken cancellationToken)
	{
		var ids = request.ProductIds.Distinct().ToList();
		if (ids.Count == 0)
			return new GetMarketSourceProductReferencesResult([]);

		var products = await repository
			.Query
			.Where(p => ids.Contains(p.Id))
			.Select(p => new
			{
				p.Id,
				Sku = p.Sku.NormalizedValue,
				ProducerName = p.Producer.Name,
				MappedName = p.Producer.SourceMappings
					.Where(m => m.Source == request.Source)
					.OrderBy(m => m.Id)
					.Select(m => m.Name)
					.FirstOrDefault()
			})
			.ToListAsync(cancellationToken);

		var result = products
			.Select(p => new ResolvedMarketSourceProductReferenceDto
			{
				ProductId = p.Id,
				Sku = p.Sku,
				SourceProducerName = p.MappedName ?? p.ProducerName,
				IsMapped = p.MappedName != null
			})
			.ToList();

		return new GetMarketSourceProductReferencesResult(result);
	}
}
