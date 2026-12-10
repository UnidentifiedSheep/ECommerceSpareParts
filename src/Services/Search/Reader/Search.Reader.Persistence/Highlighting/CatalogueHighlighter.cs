using System.Buffers;
using Extensions;
using Lucene.Net.Analysis.TokenAttributes;
using Search.Enums;
using Search.Index.Fields;
using Search.Reader.Persistence.Models.Highlighting;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Highlighting;

internal static class CatalogueHighlighter
{
	public const string MarkerStart = "[[[";

	public const string MarkerEnd = "]]]";

	private const int StackLimit = 256;
	private const int RangeCapacity = 16;

	public static string? Sku(string sku, HighlightQuery query)
	{
		var text = query.Sku.AsSpan();
		if (text.IsEmpty || sku.Length == 0) return null;

		char[]? rentedChars = null;
		int[]? rentedPositions = null;
		var normalized = sku.Length <= StackLimit
			? stackalloc char[sku.Length]
			: rentedChars = ArrayPool<char>.Shared.Rent(sku.Length);
		var positions = sku.Length <= StackLimit
			? stackalloc int[sku.Length]
			: rentedPositions = ArrayPool<int>.Shared.Rent(sku.Length);
		var ranges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		try
		{
			var length = 0;
			for (var i = 0; i < sku.Length; i++)
			{
				if (!NormalizationExtensions.IsNormalizedCharacter(sku[i])) continue;
				normalized[length] = char.ToLowerInvariant(sku[i]);
				positions[length++] = i;
			}

			if (length == 0) return null;
			var value = normalized[..length];
			var modes = query.SkuModes;
			if (modes.Contains(SearchMatchType.Exact) && value.SequenceEqual(text))
				ranges.Add(0, length);
			else if (text.Length >= 2 && modes.Contains(SearchMatchType.StartsWith) && value.StartsWith(text))
				ranges.Add(0, text.Length);
			else if (text.Length >= 2 && modes.Contains(SearchMatchType.Contains))
				AddOccurrences(ref ranges, value, text, StringComparison.Ordinal);
			else if (text.Length >= 4 && modes.Contains(SearchMatchType.Fuzzy) && IsFuzzyMatch(value, text))
				ranges.Add(0, length);

			if (ranges.Count == 0) return null;
			var mapped = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
			try
			{
				foreach (var (start, end) in ranges.Items)
					mapped.Add(positions[start], positions[end - 1] + 1);
				return Mark(sku, mapped.Merge());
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

	public static string? Text<TEntity>(TextIndexField<TEntity> field, string value, HighlightQuery query)
	{
		var text = query.Text.AsSpan();
		if (text.IsEmpty || value.Length == 0) return null;

		var modes = query.TextModes;
		var ranges = new RangeBuilder(stackalloc (int, int)[RangeCapacity]);
		try
		{
			var span = value.AsSpan();
			if (modes.Contains(SearchMatchType.Exact) && span.Equals(text, StringComparison.OrdinalIgnoreCase))
				ranges.Add(0, value.Length);
			else if (text.Length >= 2 && modes.Contains(SearchMatchType.StartsWith) &&
				span.StartsWith(text, StringComparison.OrdinalIgnoreCase))
				ranges.Add(0, text.Length);

			var contains = text.Length >= 2 && modes.Contains(SearchMatchType.Contains);
			if (contains)
				AddOccurrences(ref ranges, span, text, StringComparison.OrdinalIgnoreCase);

			var fuzzy = text.Length >= 4 && modes.Contains(SearchMatchType.Fuzzy);
			if ((contains || fuzzy) && query.Tokens.Count > 0)
				AddTokenMatches(ref ranges, field, value, query.Tokens, contains, fuzzy);

			return ranges.Count == 0 ? null : Mark(value, ranges.Merge());
		}
		finally
		{
			ranges.Dispose();
		}
	}

	private static void AddTokenMatches<TEntity>(
		ref RangeBuilder ranges,
		TextIndexField<TEntity> field,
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
			using (var stream = field.SearchAnalyzer.GetTokenStream(field.Name, value))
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
						if (fuzzy && !(isFuzzy && fuzzyFound[i]) && IsFuzzyMatch(token, queryToken))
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

	private static string Mark(string value, ReadOnlySpan<(int Start, int End)> ranges)
	{
		var length = value.Length + ranges.Length * (MarkerStart.Length + MarkerEnd.Length);
		char[]? rented = null;
		var buffer = length <= StackLimit * 2 ? stackalloc char[length] : rented = ArrayPool<char>.Shared.Rent(length);
		try
		{
			var source = value.AsSpan();
			var written = 0;
			var position = 0;
			foreach (var (start, end) in ranges)
			{
				source[position..start].CopyTo(buffer[written..]);
				written += start - position;
				MarkerStart.CopyTo(buffer[written..]);
				written += MarkerStart.Length;
				source[start..end].CopyTo(buffer[written..]);
				written += end - start;
				MarkerEnd.CopyTo(buffer[written..]);
				written += MarkerEnd.Length;
				position = end;
			}

			source[position..].CopyTo(buffer[written..]);
			return new string(buffer[..length]);
		}
		finally
		{
			if (rented is not null) ArrayPool<char>.Shared.Return(rented);
		}
	}

	private static bool IsFuzzyMatch(ReadOnlySpan<char> value, ReadOnlySpan<char> term)
	{
		if (value.IsEmpty || term.IsEmpty || value[0] != term[0]) return false;
		var maxEdits = QueryParts.AutoFuzziness(term.Length);
		if (Math.Abs(value.Length - term.Length) > maxEdits) return false;
		return maxEdits == 0 ? value.SequenceEqual(term) : IsWithinDistance(value, term, maxEdits);
	}

	private static bool IsWithinDistance(ReadOnlySpan<char> left, ReadOnlySpan<char> right, int maxEdits)
	{
		var width = right.Length + 1;
		int[]? rented = null;
		var buffer = width * 3 <= StackLimit * 3
			? stackalloc int[width * 3]
			: rented = ArrayPool<int>.Shared.Rent(width * 3);
		try
		{
			var beforePrevious = buffer[..width];
			var previous = buffer.Slice(width, width);
			var current = buffer.Slice(width * 2, width);
			for (var j = 0; j < width; j++)
				previous[j] = j;

			for (var i = 1; i <= left.Length; i++)
			{
				current[0] = i;
				var rowMinimum = i;
				for (var j = 1; j < width; j++)
				{
					var cost = left[i - 1] == right[j - 1] ? 0 : 1;
					var distance = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
					if (i > 1 && j > 1 && left[i - 1] == right[j - 2] && left[i - 2] == right[j - 1])
						distance = Math.Min(distance, beforePrevious[j - 2] + 1);
					current[j] = distance;
					rowMinimum = Math.Min(rowMinimum, distance);
				}

				if (rowMinimum > maxEdits) return false;
				var recycled = beforePrevious;
				beforePrevious = previous;
				previous = current;
				current = recycled;
			}

			return previous[right.Length] <= maxEdits;
		}
		finally
		{
			if (rented is not null) ArrayPool<int>.Shared.Return(rented);
		}
	}
}
