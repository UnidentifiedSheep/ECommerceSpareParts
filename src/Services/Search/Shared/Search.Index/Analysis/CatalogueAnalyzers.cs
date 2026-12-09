using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Core;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Util;

namespace Search.Index.Analysis;

public static class CatalogueAnalyzers
{
	public const LuceneVersion Version = LuceneVersion.LUCENE_48;

	public const int MinGram = 2;

	public const int MaxGram = 20;

	public static Analyzer Search { get; } = Analyzer.NewAnonymous((_, reader) =>
	{
		var tokenizer = new StandardTokenizer(Version, reader);
		return new TokenStreamComponents(tokenizer, new LowerCaseFilter(Version, tokenizer));
	});

	public static Analyzer Prefix { get; } = Analyzer.NewAnonymous((_, reader) =>
	{
		var tokenizer = new LetterOrDigitEdgeNGramTokenizer(Version, reader, MinGram, MaxGram);
		return new TokenStreamComponents(tokenizer, new LowerCaseFilter(Version, tokenizer));
	});

	public static Analyzer Contains { get; } = Analyzer.NewAnonymous((_, reader) =>
	{
		var tokenizer = new LetterOrDigitNGramTokenizer(Version, reader, MinGram, MaxGram);
		return new TokenStreamComponents(tokenizer, new LowerCaseFilter(Version, tokenizer));
	});
}
