using Extensions;
using Lucene.Net.Analysis;
using Search.Enums;
using Search.Index.Analysis;

namespace Search.Reader.Persistence.Models.Highlighting;

internal sealed class HighlightQuery
{
	private HighlightQuery(
		string text,
		string keyword,
		IReadOnlyList<string> tokens,
		IReadOnlySet<SearchMatchType> keywordModes,
		IReadOnlySet<SearchMatchType> textModes,
		Analyzer analyzer)
	{
		Text = text;
		Keyword = keyword;
		Tokens = tokens;
		KeywordModes = keywordModes;
		TextModes = textModes;
		Analyzer = analyzer;
	}

	public string Text { get; }

	public string Keyword { get; }

	public IReadOnlyList<string> Tokens { get; }

	public IReadOnlySet<SearchMatchType> KeywordModes { get; }

	public IReadOnlySet<SearchMatchType> TextModes { get; }

	public Analyzer Analyzer { get; }

	public static HighlightQuery Create(
		string query,
		IReadOnlySet<SearchMatchType> keywordModes,
		IReadOnlySet<SearchMatchType> textModes,
		Analyzer analyzer)
	{
		var text = query.Trim();
		return new HighlightQuery(
			text,
			text.OnlyCharacterToLower(),
			text.Length == 0 ? [] : analyzer.Analyze(text),
			keywordModes,
			textModes,
			analyzer);
	}
}
