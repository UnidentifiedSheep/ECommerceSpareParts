using Application.Common.Models;
using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Models.Searching;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Repositories;

internal sealed class ProducerSearchRepository(ReplicaIndex<Producer> index, ProducerIndexSchema schema)
	: IProducerSearchRepository
{
	public Task<IReadOnlyCollection<Producer>> Search(
		string? query,
		Pagination pagination,
		CancellationToken cancellationToken = default)
	{
		var text = query?.Trim() ?? string.Empty;
		var search = new BooleanQuery();
		if (QueryParts.Match(schema.Name, text, Occur.SHOULD) is { } name)
			search.Add(name.Boost(2), Occur.SHOULD);
		if (QueryParts.Match(schema.Aliases, text, Occur.SHOULD) is { } aliases)
			search.Add(aliases, Occur.SHOULD);
		if (search.Clauses.Count == 0)
			return Task.FromResult<IReadOnlyCollection<Producer>>([]);

		var result = SearchPages.Execute(
			index,
			new SearchRequest(search, new Sort(SortField.FIELD_SCORE, schema.SortById()), pagination));
		return Task.FromResult<IReadOnlyCollection<Producer>>(result.Hits.Select(hit => hit.Document).ToArray());
	}
}
