using Search.Index.Analysis;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Highlighting;

internal static class CatalogueHighlightQuery
{
	public static HighlightQuery? From(CatalogueSearchCriteria criteria)
		=> criteria.IncludeHighlights && !string.IsNullOrWhiteSpace(criteria.Query)
			? HighlightQuery.Create(criteria.Query, criteria.SkuModes, criteria.NameModes, CatalogueAnalyzers.Search)
			: null;
}
