using Lucene.Net.Analysis.NGram;
using Lucene.Net.Util;

namespace Search.Index.Analysis;

internal sealed class LetterOrDigitEdgeNGramTokenizer(
	LuceneVersion version,
	TextReader input,
	int minGram,
	int maxGram) : EdgeNGramTokenizer(
	version,
	input,
	minGram,
	maxGram)
{
	protected override bool IsTokenChar(int chr) => TokenCharacters.IsLetterOrDigit(chr);
}
