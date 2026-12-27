using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Queries.ProducerSourceMappings;

public record GetProducersSourceMappingsQuery(IReadOnlyCollection<int> ProducerIds)
	: IQuery<GetProducersSourceMappingsResult>;

public record GetProducersSourceMappingsResult(Dictionary<int, List<ProducerSourceMappingDto>> Mappings);

public class GetProducersSourceMappingsHandler(
	IReadRepository<ProducerSourceMapping, int> repository,
	IProjectionProvider<ProducerSourceMapping, ProducerSourceMappingDto> projectionProvider)
	: IQueryHandler<GetProducersSourceMappingsQuery, GetProducersSourceMappingsResult>
{
	public async Task<GetProducersSourceMappingsResult> Handle(
		GetProducersSourceMappingsQuery request,
		CancellationToken cancellationToken)
	{
		var mappings =
			(await repository
				.Query
				.Where(x => request.ProducerIds.Contains(x.ProducerId))
				.Project(projectionProvider)
				.ToListAsync(cancellationToken))
			.GroupBy(x => x.ProducerId)
			.ToDictionary(x => x.Key, x => x.ToList());

		return new GetProducersSourceMappingsResult(mappings);
	}
}
