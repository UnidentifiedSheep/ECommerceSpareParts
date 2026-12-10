using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Models;
using Search.Reader.Application.Dtos.Producers;
using Search.Reader.Application.Interfaces;
using Search.Entities;

namespace Search.Reader.Application.Queries.Producers.SearchProducers;

public record SearchProducersQuery(string? Query, Pagination Pagination) : IQuery<SearchProducersResult>;

public record SearchProducersResult(IReadOnlyCollection<ProducerSearchDto> Producers);

public class SearchProducersHandler(
	IProducerSearchRepository producerRepository,
	IProjectionProvider<Producer, ProducerSearchDto> projection)
	: IQueryHandler<SearchProducersQuery, SearchProducersResult>
{
	public async Task<SearchProducersResult> Handle(
		SearchProducersQuery request,
		CancellationToken cancellationToken)
	{
		var producers = await producerRepository.Search(
			request.Query,
			request.Pagination,
			cancellationToken);

		return new SearchProducersResult(producers.Select(projection.ProjectionFunc).ToArray());
	}
}
