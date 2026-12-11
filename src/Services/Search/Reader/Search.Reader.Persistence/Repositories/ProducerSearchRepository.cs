using Application.Common.Models;
using Search.Entities;
using Search.Reader.Application.Interfaces;
using Search.Reader.Persistence.Catalogue;
using Search.Reader.Persistence.Execution;
using Search.Reader.Persistence.Indexing;

namespace Search.Reader.Persistence.Repositories;

internal sealed class ProducerSearchRepository(ReplicaIndex<Producer> index, ProducerSearchRequestBuilder builder)
	: IProducerSearchRepository
{
	public IReadOnlyCollection<Producer> Search(string? query, Pagination pagination)
		=> builder.Build(query, pagination) is { } request
			? SearchPages.Execute(index, request).Hits.Select(hit => hit.Document).ToArray()
			: [];
}
