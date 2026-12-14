using Lucene.Net.Search;

namespace Search.Reader.Persistence.Querying;

internal static class QueryParts
{
	public static TQuery Boost<TQuery>(this TQuery query, float boost) where TQuery : Query
	{
		query.Boost = boost;
		return query;
	}

	public static Query Any(IEnumerable<Query> queries)
	{
		var query = new BooleanQuery();
		foreach (var item in queries)
			query.Add(item, Occur.SHOULD);
		return query;
	}

	public static BooleanQuery NewFilter() => new() { { new MatchAllDocsQuery(), Occur.MUST } };

	public static BooleanQuery? NonEmpty(BooleanQuery filter) => filter.Clauses.Count <= 1 ? null : filter;

	public static Query ApplyFilter(Query query, BooleanQuery? filter)
		=> filter is null ? query : new FilteredQuery(query, new QueryWrapperFilter(filter));

	public static Query ExcludeHidden(Query query, Query? hidden)
		=> hidden is null ? query : new BooleanQuery { { query, Occur.MUST }, { hidden, Occur.MUST_NOT } };
}
