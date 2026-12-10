using Lucene.Net.Analysis.NGram;
using Lucene.Net.Util;

namespace Search.Index.Analysis;

internal sealed class LetterOrDigitNGramTokenizer(
	LuceneVersion version,
	TextReader input,
	int minGram,
	int maxGram) : NGramTokenizer(
	version,
	input,
	minGram,
	maxGram)
{
	protected override bool IsTokenChar(int chr) => TokenCharacters.IsLetterOrDigit(chr);
}
