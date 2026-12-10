using System.Text;
using Search.Enums;
using Search.Index.Fields;

namespace Search.Reader.Persistence.Highlighting;

internal static class CatalogueHighlighter
{
	public const string MarkerStart = "[[[";

	public const string MarkerEnd = "]]]";

	public static string? Sku(string sku, string query, IReadOnlySet<SearchMatchType> modes)
	{
		var normalizedQuery = new StringBuilder();
		foreach (var character in query)
			if (IsSkuCharacter(character))
				normalizedQuery.Append(char.ToLowerInvariant(character));
		var text = normalizedQuery.ToString();
		if (text.Length == 0) return null;

		var normalized = new StringBuilder();
		var positions = new List<int>();
		for (var i = 0; i < sku.Length; i++)
		{
			if (!IsSkuCharacter(sku[i])) continue;
			normalized.Append(char.ToLowerInvariant(sku[i]));
			positions.Add(i);
		}

		var value = normalized.ToString();
		if (value.Length == 0) return null;
		var ranges = new List<(int Start, int End)>();
		if (modes.Contains(SearchMatchType.Exact) && value == text)
			ranges.Add((0, value.Length));
		else if (text.Length >= 2 && modes.Contains(SearchMatchType.StartsWith) &&
			value.StartsWith(text, StringComparison.Ordinal))
			ranges.Add((0, text.Length));
		else if (text.Length >= 2 && modes.Contains(SearchMatchType.Contains))
			ranges.AddRange(Occurrences(value, text));
		else if (text.Length >= 4 && modes.Contains(SearchMatchType.Fuzzy) && IsFuzzyMatch(value, text))
			ranges.Add((0, value.Length));

		return Mark(sku, ranges.Select(range => (positions[range.Start], positions[range.End - 1] + 1)));
	}

	public static string? Text<TEntity>(
		TextIndexField<TEntity> field,
		string value,
		string query,
		IReadOnlySet<SearchMatchType> modes)
	{
		var text = query.Trim();
		if (text.Length == 0 || value.Length == 0) return null;

		var ranges = new List<(int Start, int End)>();
		var lowerValue = value.ToLowerInvariant();
		var lowerText = text.ToLowerInvariant();
		if (lowerValue.Length == value.Length)
		{
			if (modes.Contains(SearchMatchType.Exact) && lowerValue == lowerText)
				ranges.Add((0, value.Length));
			else if (text.Length >= 2 && modes.Contains(SearchMatchType.StartsWith) &&
				lowerValue.StartsWith(lowerText, StringComparison.Ordinal))
				ranges.Add((0, lowerText.Length));
			if (text.Length >= 2 && modes.Contains(SearchMatchType.Contains))
				ranges.AddRange(Occurrences(lowerValue, lowerText));
		}

		var queryTokens = field.Analyze(text);
		var valueTokens = field.Tokenize(value);
		if (queryTokens.Count > 0 && text.Length >= 2 && modes.Contains(SearchMatchType.Contains))
			ranges.AddRange(TokenMatches(valueTokens, queryTokens, (token, term) => token == term));
		if (queryTokens.Count > 0 && text.Length >= 4 && modes.Contains(SearchMatchType.Fuzzy))
			ranges.AddRange(TokenMatches(valueTokens, queryTokens, IsFuzzyMatch));

		return Mark(value, ranges);
	}

	private static IEnumerable<(int Start, int End)> TokenMatches(
		IReadOnlyList<Index.Models.AnalyzedToken> valueTokens,
		IReadOnlyList<string> queryTokens,
		Func<string, string, bool> matches)
	{
		var matched = valueTokens.Where(token => queryTokens.Any(term => matches(token.Term, term))).ToArray();
		var allFound = queryTokens.All(term => valueTokens.Any(token => matches(token.Term, term)));
		return allFound ? matched.Select(token => (token.Start, token.End)) : [];
	}

	private static IEnumerable<(int Start, int End)> Occurrences(string value, string text)
	{
		for (var index = value.IndexOf(text, StringComparison.Ordinal);
			index >= 0;
			index = value.IndexOf(text, index + 1, StringComparison.Ordinal))
			yield return (index, index + text.Length);
	}

	private static string? Mark(string value, IEnumerable<(int Start, int End)> ranges)
	{
		var merged = new List<(int Start, int End)>();
		foreach (var range in ranges.Where(range => range.End > range.Start).OrderBy(range => range.Start))
		{
			if (merged.Count > 0 && range.Start <= merged[^1].End)
				merged[^1] = (merged[^1].Start, Math.Max(merged[^1].End, range.End));
			else
				merged.Add(range);
		}

		if (merged.Count == 0) return null;
		var result = new StringBuilder(value.Length + merged.Count * (MarkerStart.Length + MarkerEnd.Length));
		var position = 0;
		foreach (var (start, end) in merged)
		{
			result.Append(value, position, start - position).Append(MarkerStart);
			result.Append(value, start, end - start).Append(MarkerEnd);
			position = end;
		}

		return result.Append(value, position, value.Length - position).ToString();
	}

	private static bool IsFuzzyMatch(string value, string term)
		=> value.Length > 0 && term.Length > 0 && value[0] == term[0] &&
			Distance(value, term) <= Querying.QueryParts.AutoFuzziness(term.Length);

	private static int Distance(string left, string right)
	{
		var distances = new int[left.Length + 1, right.Length + 1];
		for (var i = 0; i <= left.Length; i++) distances[i, 0] = i;
		for (var j = 0; j <= right.Length; j++) distances[0, j] = j;
		for (var i = 1; i <= left.Length; i++)
		for (var j = 1; j <= right.Length; j++)
		{
			var cost = left[i - 1] == right[j - 1] ? 0 : 1;
			distances[i, j] = Math.Min(
				Math.Min(distances[i - 1, j] + 1, distances[i, j - 1] + 1),
				distances[i - 1, j - 1] + cost);
			if (i > 1 && j > 1 && left[i - 1] == right[j - 2] && left[i - 2] == right[j - 1])
				distances[i, j] = Math.Min(distances[i, j], distances[i - 2, j - 2] + 1);
		}

		return distances[left.Length, right.Length];
	}

	private static bool IsSkuCharacter(char character)
		=> character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or >= 'а' and <= 'я' or
			>= 'А' and <= 'Я';
}
