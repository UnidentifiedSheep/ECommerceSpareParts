using Application.Common.Models;
using FluentAssertions;
using Search.Entities;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class CatalogueTextSearchTests : IAsyncLifetime
{
	private const string ExhaustBellowsName =
		"Гофра глушителя D:121 L:1000 о.н MAN  81152100033 / Dinex 94120 (материал - цинк)";

	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await _indexes.InitializeAsync();
		await _indexes.ProductWriter.ApplyUpdates(
			[
				Core(123, "EXH-A", ExhaustBellowsName),
				Core(124, "EXH-B", "Гофра D:110 L:1000"),
				Core(125, "EXH-C", "Труба D:121 L:1000"),
				Core(126, "AB-12345", "Bosch oil filter"),
				Core(127, "W 712/75", "Air filter element"),
				Core(128, "EKO-01.213", "Фильтр EKO*01?213 салонный"),
				Core(129, "DEL-1", "Deleted Bosch") with { ReadinessStatus = ProductReadinessStatus.Deleted }
			],
			Token);
		await _indexes.CandidateWriter.Upsert(
			[
				Candidate(Guid.Parse("00000000-0000-0000-0000-000000000001"), [ExhaustBellowsName, "Компенсатор выхлопной"]),
				Candidate(Guid.NewGuid(), ["Гофра D:110 L:1000"]),
				Candidate(Guid.NewGuid(), ["Труба D:121 L:1000"])
			],
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Theory]
	[InlineData("bosch")]
	[InlineData("ab12")]
	[InlineData("AB-12345")]
	[InlineData("12345")]
	public void DefaultModes_FindProductBySkuOrNameAndHideDeleted(string query)
		=> (Find(query, CatalogueSearchDefaults.SkuModes, CatalogueSearchDefaults.NameModes))
			.Should()
			.Equal(126);

	[Theory]
	[InlineData("гофра 121")]
	[InlineData("ГОФРА 121")]
	[InlineData("121 гофра")]
	[InlineData("гофра глушителя")]
	[InlineData("глушителя D:121")]
	[InlineData("81152100033 / Dinex 94120")]
	[InlineData("лушит")]
	public void NameContains_FindsSeparatedTermsAndContiguousSubstrings(string query)
		=> (Find(query, [], [SearchMatchType.Contains])).Should().Equal(123);

	[Theory]
	[InlineData("гофра 122")]
	[InlineData("шланг 121")]
	public void NameContains_RequiresEveryTerm(string query)
		=> (Find(query, [], [SearchMatchType.Contains])).Should().BeEmpty();

	[Fact]
	public void NameStartsWith_UsesTheWholeValuePrefix()
	{
		(Find("air filter", [], [SearchMatchType.StartsWith])).Should().Equal(127);
		(Find("filter", [], [SearchMatchType.StartsWith])).Should().BeEmpty();
	}

	[Fact]
	public void NameContains_TreatsWildcardCharactersLiterally()
		=> (Find("EKO*01?213", [], [SearchMatchType.Contains])).Should().Equal(128);

	[Fact]
	public void NameFuzzy_ToleratesTyposButRequiresEveryToken()
	{
		(Find("air fiter", [], [SearchMatchType.Fuzzy])).Should().Equal(127);
		(Find("air fiter zzzzzz", [], [SearchMatchType.Fuzzy])).Should().BeEmpty();
	}

	[Fact]
	public void SkuModes_MatchExactPrefixContainsAndFuzzy()
	{
		(Find("w71275", [SearchMatchType.Exact], [])).Should().Equal(127);
		(Find("w712", [SearchMatchType.Exact], [])).Should().BeEmpty();
		(Find("W 712", [SearchMatchType.StartsWith], [])).Should().Equal(127);
		(Find("1275", [SearchMatchType.StartsWith], [])).Should().BeEmpty();
		(Find("1275", [SearchMatchType.Contains], [])).Should().Equal(127);
		(Find("w71276", [SearchMatchType.Fuzzy], [])).Should().Equal(127);
	}

	[Fact]
	public void ShortQueryWithOnlyFuzzyModes_MatchesNothing()
		=> (Find("ab1", [SearchMatchType.Fuzzy], [SearchMatchType.Fuzzy])).Should().BeEmpty();

	[Fact]
	public async Task ExactSkuMatch_RanksAboveNameMatches()
	{
		await _indexes.ProductWriter.ApplyUpdates([Core(130, "BOSCH", "Clamp")], Token);
		_indexes.Sync();

		(Find("bosch", CatalogueSearchDefaults.SkuModes, CatalogueSearchDefaults.NameModes, sorted: false))
			.Should()
			.Equal(130, 126);
	}

	[Theory]
	[InlineData("w71275", new[] { SearchMatchType.Exact }, new SearchMatchType[0])]
	[InlineData("W 712", new[] { SearchMatchType.StartsWith }, new SearchMatchType[0])]
	[InlineData("1275", new[] { SearchMatchType.Contains }, new SearchMatchType[0])]
	[InlineData("w71276", new[] { SearchMatchType.Fuzzy }, new SearchMatchType[0])]
	[InlineData("air filter element", new SearchMatchType[0], new[] { SearchMatchType.Exact })]
	[InlineData("air filter", new SearchMatchType[0], new[] { SearchMatchType.StartsWith })]
	[InlineData("гофра 121", new SearchMatchType[0], new[] { SearchMatchType.Contains })]
	[InlineData("лушит", new SearchMatchType[0], new[] { SearchMatchType.Contains })]
	[InlineData("EKO*01?213", new SearchMatchType[0], new[] { SearchMatchType.Contains })]
	[InlineData("air fiter", new SearchMatchType[0], new[] { SearchMatchType.Fuzzy })]
	[InlineData("bosch", new[] { SearchMatchType.Exact, SearchMatchType.StartsWith, SearchMatchType.Contains }, new[] { SearchMatchType.Exact, SearchMatchType.StartsWith, SearchMatchType.Fuzzy })]
	[InlineData("ab12", new[] { SearchMatchType.Exact, SearchMatchType.StartsWith, SearchMatchType.Contains }, new[] { SearchMatchType.Exact, SearchMatchType.StartsWith, SearchMatchType.Fuzzy })]
	public void EveryFoundProduct_IsHighlighted(
		string query,
		SearchMatchType[] skuModes,
		SearchMatchType[] nameModes)
	{
		var result = _indexes.Products.Search(ProductCriteria(query, skuModes, nameModes, includeHighlights: true));

		result.Hits.Should().NotBeEmpty();
		result.Hits.Should().AllSatisfy(hit => hit.Highlights.Should().NotBeNullOrEmpty());
	}

	[Theory]
	[InlineData("гофра 121", new SearchMatchType[0], new[] { SearchMatchType.Contains })]
	[InlineData("exh", new[] { SearchMatchType.Exact }, new SearchMatchType[0])]
	[InlineData("компенсатор", new SearchMatchType[0], new[] { SearchMatchType.StartsWith })]
	[InlineData("глушитля", new SearchMatchType[0], new[] { SearchMatchType.Fuzzy })]
	public void EveryFoundCandidate_IsHighlighted(
		string query,
		SearchMatchType[] skuModes,
		SearchMatchType[] nameModes)
	{
		var result = _indexes.Candidates.Search(CandidateCriteria(query, skuModes, nameModes, includeHighlights: true));

		result.Hits.Should().NotBeEmpty();
		result.Hits.Should().AllSatisfy(hit => hit.Highlights.Should().NotBeNullOrEmpty());
	}

	[Theory]
	[InlineData("гофра 121", true)]
	[InlineData("гофра 122", false)]
	public void CandidateNameContains_RequiresAllTermsInOneName(string query, bool matches)
	{
		var result = _indexes.Candidates.Search(CandidateCriteria(query, [], [SearchMatchType.Contains]));

		if (matches)
			result.Hits.Should().ContainSingle().Which.Document.Id.Should().Be(Guid.Parse("00000000-0000-0000-0000-000000000001"));
		else
			result.Hits.Should().BeEmpty();
	}

	private int[] Find(
		string query,
		IEnumerable<SearchMatchType> skuModes,
		IEnumerable<SearchMatchType> nameModes,
		bool sorted = true)
	{
		var result = _indexes.Products.Search(ProductCriteria(query, skuModes, nameModes));
		var ids = result.Hits.Select(hit => hit.Document.Id);
		return (sorted ? ids.Order() : ids).ToArray();
	}

	private static ProductSearchCriteria ProductCriteria(
		string query,
		IEnumerable<SearchMatchType> skuModes,
		IEnumerable<SearchMatchType> nameModes,
		bool includeHighlights = false)
		=> new() { Text = Text(query, skuModes, nameModes, includeHighlights), Pagination = new Pagination(0, 20) };

	private static CatalogueCandidateSearchCriteria CandidateCriteria(
		string query,
		IEnumerable<SearchMatchType> skuModes,
		IEnumerable<SearchMatchType> nameModes,
		bool includeHighlights = false)
		=> new()
		{
			Text = Text(query, skuModes, nameModes, includeHighlights),
			MappingStatus = CandidateMappingStatus.All,
			Pagination = new Pagination(0, 20)
		};

	private static CatalogueTextCriteria Text(
		string query,
		IEnumerable<SearchMatchType> skuModes,
		IEnumerable<SearchMatchType> nameModes,
		bool includeHighlights)
		=> new()
		{
			Query = query,
			SkuModes = skuModes.ToHashSet(),
			NameModes = nameModes.ToHashSet(),
			IncludeHighlights = includeHighlights
		};

	private static ProductCoreUpdate Core(int id, string sku, string name)
		=> new()
		{
			ProductId = id,
			UpdatedAt = DateTime.UtcNow,
			Sku = sku,
			NormalizedSku = Extensions.NormalizationExtensions.OnlyCharacterToLower(sku),
			Name = name,
			ProducerId = 1,
			ReadinessStatus = ProductReadinessStatus.Ready
		};

	private static CatalogueCandidate Candidate(Guid id, IReadOnlyCollection<string> names)
		=> new()
		{
			Id = id,
			Sku = "EXH",
			NormalizedSku = "exh",
			ProducerId = 1,
			MappedProductId = null,
			Names = names
		};
}
