using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;
using Search.Index.Models;

namespace Search.Index.Analysis;

public static class AnalyzerExtensions
{
	public static IReadOnlyList<AnalyzedToken> Tokenize(this Analyzer analyzer, string text, string field = "")
	{
		var tokens = new List<AnalyzedToken>();
		using var stream = analyzer.GetTokenStream(field, text);
		var term = stream.AddAttribute<ICharTermAttribute>();
		var offset = stream.AddAttribute<IOffsetAttribute>();
		stream.Reset();
		while (stream.IncrementToken())
			tokens.Add(new AnalyzedToken(term.ToString(), offset.StartOffset, offset.EndOffset));
		stream.End();
		return tokens;
	}

	public static IReadOnlyList<string> Analyze(this Analyzer analyzer, string text, string field = "")
		=> analyzer.Tokenize(text, field).Select(token => token.Term).ToArray();
}
