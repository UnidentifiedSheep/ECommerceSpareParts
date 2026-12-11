using Search.Enums;

namespace Search.Reader.Application.Models.CatalogueSearch;

public static class SearchMatchRules
{
	public const int FuzzyPrefixLength = 1;

	public static int MinLength(SearchMatchType mode) => mode switch
	{
		SearchMatchType.Exact => 1,
		SearchMatchType.StartsWith or SearchMatchType.Contains => 2,
		SearchMatchType.Fuzzy => 4,
		_ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
	};

	public static int MaxEdits(int length) => length switch
	{
		<= 2 => 0,
		<= 5 => 1,
		_ => 2
	};

	public static bool Allows(this IReadOnlySet<SearchMatchType> modes, SearchMatchType mode, int length)
		=> length >= MinLength(mode) && modes.Contains(mode);
}
