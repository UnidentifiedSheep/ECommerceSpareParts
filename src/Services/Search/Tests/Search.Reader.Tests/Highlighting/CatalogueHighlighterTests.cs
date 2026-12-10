using FluentAssertions;
using Search.Enums;
using Search.Index.Schemas;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Tests.Highlighting;

public sealed class CatalogueHighlighterTests
{
	private static readonly ProductIndexSchema Schema = new();

	[Theory]
	[InlineData("OC-90", "oc90", SearchMatchType.Exact, "[[[OC-90]]]")]
	[InlineData("W 712/75", "w712", SearchMatchType.StartsWith, "[[[W 712]]]/75")]
	[InlineData("HU 7008 z", "7008", SearchMatchType.Contains, "HU [[[7008]]] z")]
	[InlineData("AB-AB-AB", "ab", SearchMatchType.Contains, "[[[AB]]]-[[[AB]]]-[[[AB]]]")]
	[InlineData("A-A-A", "aa", SearchMatchType.Contains, "[[[A-A-A]]]")]
	[InlineData("W 712/75", "w71276", SearchMatchType.Fuzzy, "[[[W 712/75]]]")]
	[InlineData("W 712/75", "x71275", SearchMatchType.Fuzzy, null)]
	[InlineData("W 712/75", "w7", SearchMatchType.Exact, null)]
	[InlineData("---", "w712", SearchMatchType.Contains, null)]
	public void Sku_MarksMatchInOriginalForm(string sku, string query, SearchMatchType mode, string? expected)
		=> Sku(sku, query, mode).Should().Be(expected);

	[Fact]
	public void Sku_PrefersExactOverOtherModes()
		=> Sku("OC-90", "OC 90", SearchMatchType.Exact, SearchMatchType.Contains).Should().Be("[[[OC-90]]]");

	[Theory]
	[InlineData("Oil filter", "OIL FILTER", SearchMatchType.Exact, "[[[Oil filter]]]")]
	[InlineData("Air filter element", "air f", SearchMatchType.StartsWith, "[[[Air f]]]ilter element")]
	[InlineData("Масляный фильтр MANN", "фильтр", SearchMatchType.Contains, "Масляный [[[фильтр]]] MANN")]
	[InlineData("Гофра D:121", "а D:1", SearchMatchType.Contains, "Гофр[[[а D:1]]]21")]
	[InlineData("Гофра D:121 L:1000", "121 гофра", SearchMatchType.Contains, "[[[Гофра]]] D:[[[121]]] L:1000")]
	[InlineData("Air filter element", "air fiter", SearchMatchType.Fuzzy, "[[[Air]]] [[[filter]]] element")]
	[InlineData("Air filter element", "air fiter zzzzzz", SearchMatchType.Fuzzy, null)]
	[InlineData("Air filter element", "fuel", SearchMatchType.Contains, null)]
	[InlineData("Air filter element", "", SearchMatchType.Contains, null)]
	public void Text_MarksMatchedSubstringsAndTokens(string value, string query, SearchMatchType mode, string? expected)
		=> Text(value, query, mode).Should().Be(expected);

	[Fact]
	public void Text_FuzzyRequiresSameFirstCharacter()
		=> Text("Bosch filter", "posch", SearchMatchType.Fuzzy).Should().BeNull();

	[Fact]
	public void Text_FuzzyHandlesLongTokens()
	{
		var token = new string('ж', 200);
		Text($"x {token}", $"{token[..^1]}з", SearchMatchType.Fuzzy).Should().Be($"x [[[{token}]]]");
	}

	private static string? Sku(string sku, string query, params SearchMatchType[] modes)
		=> CatalogueHighlighter.Sku(sku, Query(query, modes));

	private static string? Text(string value, string query, params SearchMatchType[] modes)
		=> CatalogueHighlighter.Text(Schema.Name, value, Query(query, modes));

	private static HighlightQuery Query(string query, SearchMatchType[] modes)
		=> HighlightQuery.Create(query, modes.ToHashSet(), modes.ToHashSet(), Schema.Name);
}
