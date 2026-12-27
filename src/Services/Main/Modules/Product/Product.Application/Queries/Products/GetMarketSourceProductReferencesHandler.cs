using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Modules.Product.Application.Dtos.Product.MarketSourceReferences;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.Products;

public record GetMarketSourceProductReferencesQuery(
	IReadOnlyCollection<int> ProductIds,
	IReadOnlyCollection<MarketSourceKey> Sources) : IQuery<GetMarketSourceProductReferencesResult>;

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
		var sources = request.Sources.Distinct().ToList();
		if (ids.Count == 0 || sources.Count == 0)
			return new GetMarketSourceProductReferencesResult([]);

		var products = await repository
			.Query
			.Where(p => ids.Contains(p.Id))
			.Select(p => new
			{
				p.Id,
				Sku = p.Sku.NormalizedValue,
				ProducerName = p.Producer.Name,
				Mappings = p.Producer.SourceMappings
					.Where(m => sources.Contains(m.Source))
					.OrderBy(m => m.Id)
					.Select(m => new { m.Source, m.Name })
					.ToList()
			})
			.ToListAsync(cancellationToken);

		var result = products
			.SelectMany(p => sources.Select(source =>
			{
				var mappedName = p.Mappings.FirstOrDefault(m => m.Source == source)?.Name;

				return new ResolvedMarketSourceProductReferenceDto
				{
					ProductId = p.Id,
					Source = source,
					Sku = p.Sku,
					SourceProducerName = mappedName ?? p.ProducerName,
					IsMapped = mappedName != null
				};
			}))
			.ToList();

		return new GetMarketSourceProductReferencesResult(result);
	}
}
