using Application.Common.Models;
using Application.Common.Querying;
using Contracts.Products;
using Enums.Units;
using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class EmptyQueryTests : IAsyncLifetime
{
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await _indexes.InitializeAsync();
		var updatedAt = DateTime.UtcNow;
		var writer = _indexes.ProductWriter;
		await writer.ApplyUpdates(
			new ProductSnapshot[]
				{
					new() { Id = 1, Sku = "A-1", Name = "Oil filter", ProducerId = 10, ProductGroupId = 100 },
					new() { Id = 2, Sku = "A-2", Name = "Air filter", ProducerId = 10, ProductGroupId = 100 },
					new() { Id = 3, Sku = "A-3", Name = "Fuel filter", ProducerId = 20, ProductGroupId = 200 },
					new() { Id = 4, Sku = "A-4", Name = "Cabin filter", ProducerId = 20 },
					new() { Id = 5, Sku = "A-5", Name = "Spark plug", ProducerId = 20 },
					new() { Id = 6, IsDeleted = true }
				}.Select(ProductFieldUpdate (product) => ProductCoreUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductWeightSnapshot[]
				{
					new(1, new ProductWeightData(2, WeightUnit.Kilogram)),
					new(2, new ProductWeightData(5, WeightUnit.Kilogram))
				}.Select(ProductFieldUpdate (product) => ProductWeightUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductCharacteristicsSnapshot[]
				{
					new(1, [new(1, "a")]),
					new(3, [new(1, "b")]),
					new(7, [new(1, "x")])
				}.Select(ProductFieldUpdate (product) => ProductCharacteristicsUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public void Pages_CoverAllReadyProductsOnceWithExactTotal()
	{
		var pages = new List<int>();
		for (var page = 0; page < 3; page++)
		{
			var result = Search(Criteria() with { Pagination = new Pagination(page, 2) });
			result.Total.Should().Be(5);
			pages.AddRange(result.Hits.Select(hit => hit.Document.Id));
		}

		pages.Should().HaveCount(5).And.BeEquivalentTo([1, 2, 3, 4, 5]);
	}

	[Fact]
	public void PageBeyondEnd_ReturnsNoHitsWithTotal()
	{
		var result = Search(Criteria() with { Pagination = new Pagination(5, 2) });

		result.Total.Should().Be(5);
		result.Hits.Should().BeEmpty();
	}

	[Theory]
	[InlineData("none", new[] { 1, 2, 3, 4, 5 })]
	[InlineData("producer", new[] { 3, 4, 5 })]
	[InlineData("group", new[] { 1, 2 })]
	[InlineData("weight", new[] { 2 })]
	[InlineData("withoutCharacteristic", new[] { 2, 4, 5 })]
	[InlineData("emptyProductCriteria", new[] { 1, 2, 3, 4, 5 })]
	public void Filters_CountOnlyMatchingReadyProducts(string filter, int[] expected)
	{
		var result = Search(Filtered(filter));

		result.Total.Should().Be(expected.Length);
		result.Hits.Select(hit => hit.Document.Id).Should().BeEquivalentTo(expected);
	}

	[Theory]
	[InlineData("none")]
	[InlineData("producer")]
	[InlineData("group")]
	[InlineData("weight")]
	[InlineData("withoutCharacteristic")]
	[InlineData("emptyProductCriteria")]
	public void IndexOrderTotal_MatchesSortedSearchTotal(string filter)
	{
		var criteria = Filtered(filter);

		var indexOrder = Search(criteria);
		var sorted = Search(criteria with { SortBy = [new SortExpression("id")] });

		indexOrder.Total.Should().Be(sorted.Total);
		indexOrder.Hits.Select(hit => hit.Document.Id)
			.Should()
			.BeEquivalentTo(sorted.Hits.Select(hit => hit.Document.Id));
	}

	private SearchResult<Search.Entities.Product> Search(ProductSearchCriteria criteria)
		=> _indexes.Products.Search(criteria);

	private static ProductSearchCriteria Filtered(string filter) => filter switch
	{
		"none" => Criteria(),
		"producer" => Criteria() with { ProducerIds = [20] },
		"group" => Criteria() with { ProductGroupIds = [100] },
		"weight" => Criteria() with
		{
			Attributes = new ProductAttributeCriteria
			{
				Weight = new WeightSearchCriteria { Range = new RangeCriteria<decimal> { Gte = 3 } }
			}
		},
		"withoutCharacteristic" => Criteria() with
		{
			Attributes = new ProductAttributeCriteria
			{
				Characteristics = [new CharacteristicSearchCriteria { CharacteristicId = 1, Exists = false }]
			}
		},
		"emptyProductCriteria" => Criteria() with { Attributes = new ProductAttributeCriteria() },
		_ => throw new ArgumentOutOfRangeException(nameof(filter), filter, null)
	};

	private static ProductSearchCriteria Criteria()
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = string.Empty,
				SkuModes = new HashSet<SearchMatchType>(),
				NameModes = new HashSet<SearchMatchType>()
			},
			Pagination = new Pagination(0, 20),
			SortBy = []
		};
}
