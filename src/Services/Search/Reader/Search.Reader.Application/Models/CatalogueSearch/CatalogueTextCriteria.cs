using Search.Enums;

namespace Search.Reader.Application.Models.CatalogueSearch;

public sealed record CatalogueTextCriteria
{
	public required string Query { get; init; }

	public required IReadOnlySet<SearchMatchType> SkuModes { get; init; }

	public required IReadOnlySet<SearchMatchType> NameModes { get; init; }

	public bool IncludeHighlights { get; init; }
}
