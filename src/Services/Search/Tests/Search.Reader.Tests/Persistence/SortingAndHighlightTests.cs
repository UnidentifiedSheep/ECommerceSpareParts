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
	public void Stock_SortsByTotalWithMissingValuesLast()
		=> (Ids([new SortExpression("stock", true)])).Should().Equal(3, 1, 2);

	[Fact]
	public void StockByStorage_TreatsMissingStorageAsZero()
		=> (Ids([new SortExpression("stock", false, "SPB")])).Should().Equal(1, 2, 3);

	[Fact]
	public void Sku_SortsByNormalizedSku()
		=> (Ids([new SortExpression("sku")])).Should().Equal(3, 2, 1);

	[Theory]
	[InlineData("unknown", null)]
	[InlineData("stock", " ")]
	public void InvalidSort_IsRejected(string field, string? argument)
		=> FluentActions.Invoking(() => Ids([new SortExpression(field, false, argument)]))
			.Should()
			.Throw<InvalidInputException>();

	[Fact]
	public void Pagination_ReturnsRequestedPageAndTotal()
	{
		var result = _indexes.Products.Search(
			Criteria(string.Empty, [new SortExpression("id")]) with { Pagination = new Pagination(1, 2) });

		result.Total.Should().Be(3);
		result.Hits.Select(hit => hit.Document.Id).Should().Equal(3);
	}

	[Fact]
	public void Highlights_MarkSkuInOriginalFormAndMatchedNameTokens()
	{
		var result = _indexes.Products.Search(
			Criteria("w712", [], skuModes: [SearchMatchType.StartsWith], includeHighlights: true));

		result.Hits.Should().ContainSingle().Which.Highlights!["sku"].Should().Equal("[[[W 712]]]/75");

		var byName = _indexes.Products.Search(
			Criteria("oil", [], nameModes: [SearchMatchType.Contains], includeHighlights: true));

		byName.Hits.Should().ContainSingle().Which.Highlights!["name"].Should().Equal("[[[Oil]]] filter");
	}

	[Fact]
	public void Highlights_AreEmptyWhenNotRequested()
	{
		var result = _indexes.Products.Search(
			Criteria("oil", [], nameModes: [SearchMatchType.Contains]));

		result.Hits.Should().ContainSingle().Which.Highlights.Should().BeNull();
	}

	private int[] Ids(IReadOnlyCollection<SortExpression> sortBy)
		=> _indexes.Products.Search(Criteria(string.Empty, sortBy))
			.Hits.Select(hit => hit.Document.Id)
			.ToArray();

	private static ProductSearchCriteria Criteria(
		string query,
		IReadOnlyCollection<SortExpression> sortBy,
		SearchMatchType[]? skuModes = null,
		SearchMatchType[]? nameModes = null,
		bool includeHighlights = false)
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = query,
				SkuModes = (skuModes ?? []).ToHashSet(),
				NameModes = (nameModes ?? []).ToHashSet(),
				IncludeHighlights = includeHighlights
			},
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
