using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Application.Common.Models;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.ProducerSourceMappings.GetProducerSourceMappings;

public record GetProducerSourceMappingsQuery(
	int ProducerId,
	IReadOnlyCollection<MarketSourceKey> Sources,
	Pagination Pagination) : IQuery<GetProducerSourceMappingsResult>;

public record GetProducerSourceMappingsResult(IReadOnlyList<ProducerSourceMappingDto> Mappings);

public class GetProducerSourceMappingsHandler(
	IReadRepository<ProducerSourceMapping, int> repository,
	IProjectionProvider<ProducerSourceMapping, ProducerSourceMappingDto> projection)
	: IQueryHandler<GetProducerSourceMappingsQuery, GetProducerSourceMappingsResult>
{
	public async Task<GetProducerSourceMappingsResult> Handle(
		GetProducerSourceMappingsQuery request,
		CancellationToken cancellationToken)
	{
		var query = repository.Query.Where(x => x.ProducerId == request.ProducerId);

		if (request.Sources.Any())
			query = query.Where(x => request.Sources.Contains(x.Source));

		var result = await query
			.Project(projection)
			.ApplyPagination(request.Pagination)
			.ToListAsync(cancellationToken);

		return new GetProducerSourceMappingsResult(result);
	}
}
