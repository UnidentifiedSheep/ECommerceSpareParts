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
			NormalizeSku(text),
			text.Length == 0 ? [] : textField.Analyze(text),
			skuModes,
			textModes);
	}

	public static bool IsSkuCharacter(char character)
		=> character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or >= 'а' and <= 'я' or
			>= 'А' and <= 'Я';

	private static string NormalizeSku(string text)
		=> string.Create(
			text.Count(IsSkuCharacter),
			text,
			static (buffer, source) =>
			{
				var length = 0;
				foreach (var character in source)
					if (IsSkuCharacter(character))
						buffer[length++] = char.ToLowerInvariant(character);
			});
}
