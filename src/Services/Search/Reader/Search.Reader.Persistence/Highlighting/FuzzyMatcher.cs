using System.Buffers;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Persistence.Highlighting;

internal static class FuzzyMatcher
{
	private const int StackLimit = 768;

	public static bool IsMatch(ReadOnlySpan<char> value, ReadOnlySpan<char> term)
	{
		var prefix = SearchMatchRules.FuzzyPrefixLength;
		if (value.IsEmpty || term.IsEmpty || value.Length < prefix || term.Length < prefix) return false;
		if (!value[..prefix].SequenceEqual(term[..prefix])) return false;
		var maxEdits = SearchMatchRules.MaxEdits(term.Length);
		if (Math.Abs(value.Length - term.Length) > maxEdits) return false;
		return maxEdits == 0 ? value.SequenceEqual(term) : IsWithinDistance(value, term, maxEdits);
	}

	private static bool IsWithinDistance(ReadOnlySpan<char> left, ReadOnlySpan<char> right, int maxEdits)
	{
		var width = right.Length + 1;
		int[]? rented = null;
		var buffer = width * 3 <= StackLimit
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
