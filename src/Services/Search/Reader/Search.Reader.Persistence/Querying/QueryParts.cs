using Lucene.Net.Search;
using Search.Index.Fields;

namespace Search.Reader.Persistence.Querying;

internal static class QueryParts
{
	public static int AutoFuzziness(int length) => length switch
	{
		<= 2 => 0,
		<= 5 => 1,
		_ => 2
	};

	public static TQuery Boost<TQuery>(this TQuery query, float boost) where TQuery : Query
	{
		query.Boost = boost;
		return query;
	}

	public static Query? Match<TEntity>(TextIndexField<TEntity> field, string text, Occur occur)
	{
		var tokens = field.Analyze(text);
		if (tokens.Count == 0) return null;
		if (tokens.Count == 1) return new TermQuery(field.Term(tokens[0]));
		var query = new BooleanQuery();
		foreach (var token in tokens)
			query.Add(new TermQuery(field.Term(token)), occur);
		return query;
	}

	public static Query? FuzzyMatch<TEntity>(TextIndexField<TEntity> field, string text)
	{
		var tokens = field.Analyze(text);
		if (tokens.Count == 0) return null;
		var query = new BooleanQuery();
		foreach (var token in tokens)
			query.Add(new FuzzyQuery(field.Term(token), AutoFuzziness(token.Length), 1), Occur.MUST);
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

	public static Query ApplyFilter(Query query, BooleanQuery filter)
		=> filter.Clauses.Count <= 1 ? query : new FilteredQuery(query, new QueryWrapperFilter(filter));
}
