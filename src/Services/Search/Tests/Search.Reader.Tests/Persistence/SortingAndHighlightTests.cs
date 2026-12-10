using Application.Common.Models;
using Application.Common.Querying;
using Exceptions;
using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class SortingAndHighlightTests : IAsyncLifetime
{
	private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await _indexes.InitializeAsync();
		await _indexes.ProductWriter.ApplyUpdates(
			[Core(1, "W 712/75", "Air filter"), Core(2, "OC-90", "Oil filter"), Core(3, "HU 7008 z", "Fuel filter")],
			Token);
		await _indexes.ProductWriter.ApplyStockUpdates(
			[
				new ProductStockUpdate(1, new Dictionary<string, int> { ["MSK"] = 5 }, Now, true),
				new ProductStockUpdate(3, new Dictionary<string, int> { ["MSK"] = 1, ["SPB"] = 8 }, Now, true)
			],
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public async Task Stock_SortsByTotalWithMissingValuesLast()
		=> (await Ids([new SortExpression("stock", true)])).Should().Equal(3, 1, 2);

	[Fact]
	public async Task StockByStorage_TreatsMissingStorageAsZero()
		=> (await Ids([new SortExpression("stock", false, "SPB")])).Should().Equal(1, 2, 3);

	[Fact]
	public async Task Sku_SortsByNormalizedSku()
		=> (await Ids([new SortExpression("sku")])).Should().Equal(3, 2, 1);

	[Theory]
	[InlineData("unknown", null)]
	[InlineData("stock", " ")]
	public async Task InvalidSort_IsRejected(string field, string? argument)
		=> await FluentActions.Awaiting(() => Ids([new SortExpression(field, false, argument)]))
			.Should()
			.ThrowAsync<InvalidInputException>();

	[Fact]
	public async Task Pagination_ReturnsRequestedPageAndTotal()
	{
		var result = await _indexes.Products.Search(
			Criteria(string.Empty, [new SortExpression("id")]) with { Pagination = new Pagination(1, 2) },
			Token);

		result.Total.Should().Be(3);
		result.Hits.Select(hit => hit.Document.Id).Should().Equal(3);
	}

	[Fact]
	public async Task Highlights_MarkSkuInOriginalFormAndMatchedNameTokens()
	{
		var result = await _indexes.Products.Search(
			Criteria("w712", []) with
			{
				SkuModes = new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
				IncludeHighlights = true
			},
			Token);

		result.Hits.Should().ContainSingle().Which.Highlights["sku"].Should().Equal("[[[W 712]]]/75");

		var byName = await _indexes.Products.Search(
			Criteria("oil", []) with
			{
				NameModes = new HashSet<SearchMatchType> { SearchMatchType.Contains },
				IncludeHighlights = true
			},
			Token);

		byName.Hits.Should().ContainSingle().Which.Highlights["name"].Should().Equal("[[[Oil]]] filter");
	}

	[Fact]
	public async Task Highlights_AreEmptyWhenNotRequested()
	{
		var result = await _indexes.Products.Search(
			Criteria("oil", []) with { NameModes = new HashSet<SearchMatchType> { SearchMatchType.Contains } },
			Token);

		result.Hits.Should().ContainSingle().Which.Highlights.Should().BeEmpty();
	}

	private async Task<int[]> Ids(IReadOnlyCollection<SortExpression> sortBy)
		=> (await _indexes.Products.Search(Criteria(string.Empty, sortBy), Token))
			.Hits.Select(hit => hit.Document.Id)
			.ToArray();

	private static CatalogueSearchCriteria Criteria(string query, IReadOnlyCollection<SortExpression> sortBy)
		=> new()
		{
			Query = query,
			SkuModes = new HashSet<SearchMatchType>(),
			NameModes = new HashSet<SearchMatchType>(),
			Pagination = new Pagination(0, 20),
			SortBy = sortBy
		};

	private static ProductCoreUpdate Core(int id, string sku, string name)
		=> new()
		{
			ProductId = id,
			UpdatedAt = Now,
			Sku = sku,
			NormalizedSku = Extensions.NormalizationExtensions.OnlyCharacterToLower(sku),
			Name = name,
			ProducerId = 1,
			ReadinessStatus = ProductReadinessStatus.Ready
		};
}
