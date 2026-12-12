using Lucene.Net.Search;
using Search.Index.Fields;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Persistence.Catalogue;

internal static class TextMatch
{
	public static Query? All<TEntity>(TextIndexField<TEntity> field, string text) => Build(field, text, Occur.MUST);

	public static Query? Any<TEntity>(TextIndexField<TEntity> field, string text) => Build(field, text, Occur.SHOULD);

	public static Query? Fuzzy<TEntity>(TextIndexField<TEntity> field, string text)
	{
		var tokens = field.Analyze(text);
		if (tokens.Count == 0) return null;
		var query = new BooleanQuery();
		foreach (var token in tokens)
			query.Add(
				new FuzzyQuery(
					field.Term(token),
					SearchMatchRules.MaxEdits(token.Length),
					SearchMatchRules.FuzzyPrefixLength),
				Occur.MUST);
		return query;
	}

	private static Query? Build<TEntity>(TextIndexField<TEntity> field, string text, Occur occur)
	{
		var tokens = field.Analyze(text);
		if (tokens.Count == 0) return null;
		if (tokens.Count == 1) return new TermQuery(field.Term(tokens[0]));
		var query = new BooleanQuery();
		foreach (var token in tokens)
			query.Add(new TermQuery(field.Term(token)), occur);
		return query;
	}
}
