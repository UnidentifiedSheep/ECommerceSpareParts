using Extensions;
using Search.Enums;
using Search.Index.Fields;

namespace Search.Reader.Persistence.Models.Highlighting;

internal sealed class HighlightQuery
{
	private HighlightQuery(
		string text,
		string sku,
		IReadOnlyList<string> tokens,
		IReadOnlySet<SearchMatchType> skuModes,
		IReadOnlySet<SearchMatchType> textModes)
	{
		Text = text;
		Sku = sku;
		Tokens = tokens;
		SkuModes = skuModes;
		TextModes = textModes;
	}

	public string Text { get; }

	public string Sku { get; }

	public IReadOnlyList<string> Tokens { get; }

	public IReadOnlySet<SearchMatchType> SkuModes { get; }

	public IReadOnlySet<SearchMatchType> TextModes { get; }

	public static HighlightQuery Create<TEntity>(
		string query,
		IReadOnlySet<SearchMatchType> skuModes,
		IReadOnlySet<SearchMatchType> textModes,
		TextIndexField<TEntity> textField)
	{
		var text = query.Trim();
		return new HighlightQuery(
			text,
			text.OnlyCharacterToLower(),
			text.Length == 0 ? [] : textField.Analyze(text),
			skuModes,
			textModes);
	}
}
