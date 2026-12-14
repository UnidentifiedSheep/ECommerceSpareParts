using Application.Common.Models;
using Lucene.Net.Search;
using Search.Index.Analysis;
using Search.Index.Schemas;
using Search.Reader.Persistence.Models.Searching;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Catalogue;

internal sealed class ProducerSearchRequestBuilder(ProducerIndexSchema schema)
{
	private Sort ByName => new(schema.Name.Keyword.Sort(), schema.SortById());

	public SearchRequest? Build(string? query, Pagination pagination)
	{
		var text = query?.Trim() ?? string.Empty;
		if (text.Length == 0)
			return new SearchRequest(new MatchAllDocsQuery(), ByName, pagination);
		if (text.Length < CatalogueAnalyzers.MinGram)
			return new SearchRequest(new PrefixQuery(schema.Name.Keyword.Term(text)), ByName, pagination);

		var search = new BooleanQuery();
		if (TextMatch.Any(schema.Name, text) is { } name)
			search.Add(name.Boost(2), Occur.SHOULD);
		if (TextMatch.Any(schema.Aliases, text) is { } aliases)
			search.Add(aliases, Occur.SHOULD);
		return search.Clauses.Count == 0
			? null
			: new SearchRequest(search, new Sort(SortField.FIELD_SCORE, schema.SortById()), pagination);
	}
}
