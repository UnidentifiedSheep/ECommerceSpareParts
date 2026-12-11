using System.Buffers;
using Extensions;
using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Highlighting;

internal sealed class Highlighter : IHighlighter
{
	private const int StackLimit = 256;
	private const int RangeCapacity = 16;

	public string? Keyword(string value, HighlightQuery query)
	{
		var text = query.Keyword.AsSpan();
		if (text.IsEmpty || value.Length == 0) return null;

		char[]? rentedChars = null;
		int[]? rentedPositions = null;
		var normalized = value.Length <= StackLimit
			? stackalloc char[value.Length]
			: rentedChars = ArrayPool<char>.Shared.Rent(value.Length);
		var positions = value.Length <= StackLimit
			? stackalloc int[value.Length]
			: rentedPositions = ArrayPool<int>.Shared.Rent(value.Length);
		var ranges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		try
		{
			var length = 0;
			for (var i = 0; i < value.Length; i++)
			{
				if (!NormalizationExtensions.IsNormalizedCharacter(value[i])) continue;
				normalized[length] = char.ToLowerInvariant(value[i]);
				positions[length++] = i;
			}

			if (length == 0) return null;
			var key = normalized[..length];
			var modes = query.KeywordModes;
			if (modes.Allows(SearchMatchType.Exact, text.Length) && key.SequenceEqual(text))
				ranges.Add(0, length);
			else if (modes.Allows(SearchMatchType.StartsWith, text.Length) && key.StartsWith(text))
				ranges.Add(0, text.Length);
			else if (modes.Allows(SearchMatchType.Contains, text.Length))
				AddOccurrences(ref ranges, key, text, StringComparison.Ordinal);
			else if (modes.Allows(SearchMatchType.Fuzzy, text.Length) && FuzzyMatcher.IsMatch(key, text))
				ranges.Add(0, length);

			if (ranges.Count == 0) return null;
			var mapped = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
			try
			{
				foreach (var (start, end) in ranges.Items)
					mapped.Add(positions[start], positions[end - 1] + 1);
				return HighlightMarker.Mark(value, mapped.Merge());
			}
			finally
			{
				mapped.Dispose();
			}
		}
		finally
		{
			ranges.Dispose();
			if (rentedChars is not null) ArrayPool<char>.Shared.Return(rentedChars);
			if (rentedPositions is not null) ArrayPool<int>.Shared.Return(rentedPositions);
		}
	}

	public string? Text(string value, HighlightQuery query)
	{
		var text = query.Text.AsSpan();
		if (text.IsEmpty || value.Length == 0) return null;

		var modes = query.TextModes;
		var ranges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		try
		{
			var span = value.AsSpan();
			if (modes.Allows(SearchMatchType.Exact, text.Length) && span.Equals(text, StringComparison.OrdinalIgnoreCase))
				ranges.Add(0, value.Length);
			else if (modes.Allows(SearchMatchType.StartsWith, text.Length) &&
				span.StartsWith(text, StringComparison.OrdinalIgnoreCase))
				ranges.Add(0, text.Length);

			var contains = modes.Allows(SearchMatchType.Contains, text.Length);
			if (contains)
				AddOccurrences(ref ranges, span, text, StringComparison.OrdinalIgnoreCase);

			var fuzzy = modes.Allows(SearchMatchType.Fuzzy, text.Length);
			if ((contains || fuzzy) && query.Tokens.Count > 0)
				AddTokenMatches(ref ranges, query.Analyzer, value, query.Tokens, contains, fuzzy);

			return ranges.Count == 0 ? null : HighlightMarker.Mark(value, ranges.Merge());
		}
		finally
		{
			ranges.Dispose();
		}
	}

	private static void AddTokenMatches(
		ref RangeBuilder ranges,
		Analyzer analyzer,
		string value,
		IReadOnlyList<string> queryTokens,
		bool contains,
		bool fuzzy)
	{
		Span<bool> exactFound = queryTokens.Count <= StackLimit
			? stackalloc bool[queryTokens.Count]
			: new bool[queryTokens.Count];
		Span<bool> fuzzyFound = queryTokens.Count <= StackLimit
			? stackalloc bool[queryTokens.Count]
			: new bool[queryTokens.Count];
		var exactRanges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		var fuzzyRanges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		try
		{
			using (var stream = analyzer.GetTokenStream(string.Empty, value))
			{
				var term = stream.AddAttribute<ICharTermAttribute>();
				var offset = stream.AddAttribute<IOffsetAttribute>();
				stream.Reset();
				while (stream.IncrementToken())
				{
					var token = term.Buffer.AsSpan(0, term.Length);
					var isExact = false;
					var isFuzzy = false;
					for (var i = 0; i < queryTokens.Count; i++)
					{
						var queryToken = queryTokens[i].AsSpan();
						if (contains && token.SequenceEqual(queryToken))
							isExact = exactFound[i] = true;
						if (fuzzy && !(isFuzzy && fuzzyFound[i]) && FuzzyMatcher.IsMatch(token, queryToken))
							isFuzzy = fuzzyFound[i] = true;
					}

					if (isExact) exactRanges.Add(offset.StartOffset, offset.EndOffset);
					if (isFuzzy) fuzzyRanges.Add(offset.StartOffset, offset.EndOffset);
				}

				stream.End();
			}

			if (contains && !exactFound.Contains(false)) ranges.AddRange(exactRanges.Items);
			if (fuzzy && !fuzzyFound.Contains(false)) ranges.AddRange(fuzzyRanges.Items);
		}
		finally
		{
			exactRanges.Dispose();
			fuzzyRanges.Dispose();
		}
	}

	private static void AddOccurrences(
		ref RangeBuilder ranges,
		ReadOnlySpan<char> value,
		ReadOnlySpan<char> text,
		StringComparison comparison)
	{
		var start = 0;
		while (start <= value.Length - text.Length)
		{
			var index = value[start..].IndexOf(text, comparison);
			if (index < 0) return;
			index += start;
			ranges.Add(index, index + text.Length);
			start = index + 1;
		}
	}
}
