using Search.Entities;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Highlighting;

internal sealed class CatalogueCandidateHighlighter(IHighlighter highlighter) : IEntityHighlighter<CatalogueCandidate>
{
	public IReadOnlyDictionary<string, IReadOnlyCollection<string>>? Highlight(
		CatalogueCandidate entity,
		HighlightQuery query)
	{
		var highlights = new Dictionary<string, IReadOnlyCollection<string>>();
		if (highlighter.Keyword(entity.Sku, query) is { } sku)
			highlights["sku"] = [sku];
		var names = entity.Names
			.Select(name => highlighter.Text(name, query))
			.OfType<string>()
			.ToArray();
		if (names.Length > 0)
			highlights["names"] = names;
		return highlights.Count == 0 ? null : highlights;
	}
}
