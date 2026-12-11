using Extensions;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Enums;
using Search.Index.Fields;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Catalogue;

internal static class CatalogueTextQuery
{
	private const float TieBreaker = 0.1f;

	public static Query Build<TEntity>(
		CatalogueTextCriteria criteria,
		KeywordIndexField<TEntity> sku,
		TextIndexField<TEntity> name)
	{
		var text = criteria.Query.Trim();
		if (text.Length == 0) return new MatchAllDocsQuery();

		var query = new BooleanQuery();
		if (BuildSku(text.OnlyCharacterToLower(), criteria.SkuModes, sku) is { } skuQuery)
			query.Add(skuQuery, Occur.SHOULD);
		if (BuildName(text, criteria.NameModes, name) is { } nameQuery)
			query.Add(nameQuery, Occur.SHOULD);
		return query;
	}

	private static Query? BuildSku<TEntity>(
		string text,
		IReadOnlySet<SearchMatchType> modes,
		KeywordIndexField<TEntity> field)
	{
		if (text.Length == 0) return null;
		var queries = new List<Query?>();
		if (modes.Allows(SearchMatchType.Exact, text.Length))
			queries.Add(new TermQuery(field.Term(text)).Boost(100));
		if (modes.Allows(SearchMatchType.StartsWith, text.Length))
			queries.Add(TextMatch.Any(field.Prefix, text)?.Boost(50));
		if (modes.Allows(SearchMatchType.Contains, text.Length))
			queries.Add(TextMatch.Any(field.Contains, text)?.Boost(20));
		if (modes.Allows(SearchMatchType.Fuzzy, text.Length))
			queries.Add(new FuzzyQuery(
					field.Term(text),
					SearchMatchRules.MaxEdits(text.Length),
					SearchMatchRules.FuzzyPrefixLength)
				.Boost(5));
		return DisMax(queries);
	}

	private static Query? BuildName<TEntity>(
		string text,
		IReadOnlySet<SearchMatchType> modes,
		TextIndexField<TEntity> field)
	{
		var keyword = field.Keyword;
		var queries = new List<Query?>();
		if (modes.Allows(SearchMatchType.Exact, text.Length))
			queries.Add(new TermQuery(keyword.Term(text)).Boost(30));
		if (modes.Allows(SearchMatchType.StartsWith, text.Length))
			queries.Add(new PrefixQuery(keyword.Term(text)).Boost(15));
		if (modes.Allows(SearchMatchType.Contains, text.Length))
		{
			queries.Add(new WildcardQuery(new Term(keyword.Name, $"*{EscapeWildcard(keyword.Normalize(text))}*")).Boost(8));
			queries.Add(TextMatch.All(field, text)?.Boost(6));
		}

		if (modes.Allows(SearchMatchType.Fuzzy, text.Length))
			queries.Add(TextMatch.Fuzzy(field, text)?.Boost(2));
		return DisMax(queries);
	}

	private static Query? DisMax(IEnumerable<Query?> queries)
	{
		var disMax = new DisjunctionMaxQuery(TieBreaker);
		var count = 0;
		foreach (var query in queries.OfType<Query>())
		{
			disMax.Add(query);
			count++;
		}

		return count == 0 ? null : disMax;
	}

	private static string EscapeWildcard(string value)
		=> value
			.Replace("\\", "\\\\", StringComparison.Ordinal)
			.Replace("*", "\\*", StringComparison.Ordinal)
			.Replace("?", "\\?", StringComparison.Ordinal);
}
