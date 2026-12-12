using Search.Entities;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Highlighting;

internal sealed class ProductHighlighter(IHighlighter highlighter) : IEntityHighlighter<Product>
{
	public IReadOnlyDictionary<string, IReadOnlyCollection<string>>? Highlight(Product entity, HighlightQuery query)
	{
		var highlights = new Dictionary<string, IReadOnlyCollection<string>>();
		if (highlighter.Keyword(entity.Sku, query) is { } sku)
			highlights["sku"] = [sku];
		if (highlighter.Text(entity.Name, query) is { } name)
			highlights["name"] = [name];
		return highlights.Count == 0 ? null : highlights;
	}
}
