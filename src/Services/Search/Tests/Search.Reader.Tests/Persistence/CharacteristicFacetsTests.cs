using Application.Common.Models;
using Contracts.Products;
using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Services;
using Search.Writer.Application.Models.ProductUpdates;
using ZiggyCreatures.Caching.Fusion;

namespace Search.Reader.Tests.Persistence;

public sealed class CharacteristicFacetsTests : IAsyncLifetime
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
					new() { Id = 201, Sku = "OIL-201", Name = "Oil filter", ProducerId = 42 },
					new() { Id = 202, Sku = "AIR-202", Name = "Air filter", ProducerId = 42 },
					new() { Id = 203, Sku = "FUEL-203", Name = "Fuel filter", ProducerId = 43 },
					new() { Id = 204, IsDeleted = true }
				}.Select(ProductFieldUpdate (product) => ProductCoreUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductCharacteristicsSnapshot[]
				{
					new(201, [new(10, "12.5"), new(20, "M10")]),
					new(202, [new(10, "100"), new(20, "M12"), new(3000, "steel")]),
					new(203, [new(10, "not a number"), new(20, "M12")]),
					new(204, [new(10, "999"), new(40, "-1")]),
					new(205, [new(10, "-5"), new(50, "1")])
				}.Select(ProductFieldUpdate (product) => ProductCharacteristicsUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public void WithoutCriteria_CountsVisibleProductsAndNumericRanges()
		=> Facets(Criteria())
			.Should()
			.Equal(
				new CharacteristicFacet(10, 3, new CharacteristicNumericRange(12.5m, 100m)),
				new CharacteristicFacet(20, 3, null),
				new CharacteristicFacet(3000, 1, null));

	[Fact]
	public void Filters_AreTheSameAsInSearch()
	{
		var criteria = Criteria() with { ProducerIds = [42] };

		Facets(criteria)
			.Should()
			.Equal(
				new CharacteristicFacet(10, 2, new CharacteristicNumericRange(12.5m, 100m)),
				new CharacteristicFacet(20, 2, null),
				new CharacteristicFacet(3000, 1, null));
		_indexes.Products.Search(criteria).Total.Should().Be(2);
	}

	[Fact]
	public void TextQuery_IsTheSameAsInSearch()
	{
		var criteria = Criteria("OIL");

		Facets(criteria)
			.Should()
			.Equal(
				new CharacteristicFacet(10, 1, new CharacteristicNumericRange(12.5m, 12.5m)),
				new CharacteristicFacet(20, 1, null));
		_indexes.Products.Search(criteria).Hits.Select(hit => hit.Document.Id).Should().Equal(201);
	}

	[Fact]
	public void CharacteristicFilter_NarrowsResult()
		=> Facets(Criteria() with
			{
				Attributes = new ProductAttributeCriteria
				{
					Characteristics =
					[
						new CharacteristicSearchCriteria
						{
							CharacteristicId = 10,
							NumericRange = new RangeCriteria<decimal> { Gte = 50 }
						}
					]
				}
			})
			.Should()
			.Equal(
				new CharacteristicFacet(10, 1, new CharacteristicNumericRange(100m, 100m)),
				new CharacteristicFacet(20, 1, null),
				new CharacteristicFacet(3000, 1, null));

	[Fact]
	public void NoMatches_ReturnsEmpty()
		=> Facets(Criteria() with { ProducerIds = [999] }).Should().BeEmpty();

	[Fact]
	public async Task MultipleSegments_AreMerged()
	{
		await _indexes.ProductWriter.ApplyUpdates(
			[
				ProductCoreUpdate.From(
					new ProductSnapshot { Id = 206, Sku = "CAB-206", Name = "Cabin filter", ProducerId = 43 },
					DateTime.UtcNow),
				ProductCharacteristicsUpdate.From(
					new ProductCharacteristicsSnapshot(206, [new(10, "250"), new(3000, "plastic")]),
					DateTime.UtcNow)
			],
			Token);
		_indexes.Sync();
		_indexes.ProductReplica.Search(searcher => searcher.IndexReader.Leaves.Count).Should().BeGreaterThan(1);

		Facets(Criteria())
			.Should()
			.Equal(
				new CharacteristicFacet(10, 4, new CharacteristicNumericRange(12.5m, 250m)),
				new CharacteristicFacet(20, 3, null),
				new CharacteristicFacet(3000, 2, null));
	}

	[Fact]
	public async Task Provider_CountsSelectedCharacteristicWithoutOwnFilter()
		=> (await Provider().GetAsync(
				Criteria() with { Attributes = Attributes(new CharacteristicSearchCriteria
				{
					CharacteristicId = 10,
					NumericRange = new RangeCriteria<decimal> { Gte = 50 }
				}) },
				Token))
			.Should()
			.Equal(
				new CharacteristicFacet(10, 3, new CharacteristicNumericRange(12.5m, 100m)),
				new CharacteristicFacet(20, 1, null),
				new CharacteristicFacet(3000, 1, null));

	[Fact]
	public async Task Provider_CountsEachSelectedCharacteristicWithOtherFilters()
		=> (await Provider().GetAsync(
				Criteria() with
				{
					Attributes = Attributes(
						new CharacteristicSearchCriteria
						{
							CharacteristicId = 10,
							NumericRange = new RangeCriteria<decimal> { Gte = 50 }
						},
						new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["M10"] })
				},
				Token))
			.Should()
			.Equal(
				new CharacteristicFacet(10, 1, new CharacteristicNumericRange(12.5m, 12.5m)),
				new CharacteristicFacet(20, 1, null));

	[Fact]
	public void Values_CountVisibleProductsWithCharacteristic()
	{
		_indexes.Products.GetCharacteristicValues(Criteria(), 20)
			.Should()
			.Equal(new CharacteristicValueFacet("M12", 2), new CharacteristicValueFacet("M10", 1));
		_indexes.Products.GetCharacteristicValues(Criteria(), 10)
			.Should()
			.Equal(
				new CharacteristicValueFacet("100", 1),
				new CharacteristicValueFacet("12.5", 1),
				new CharacteristicValueFacet("not a number", 1));
	}

	[Fact]
	public void Values_UseSameFiltersAsSearch()
		=> _indexes.Products.GetCharacteristicValues(Criteria("FUEL"), 20)
			.Should()
			.Equal(new CharacteristicValueFacet("M12", 1));

	[Fact]
	public void Values_OfMissingCharacteristic_AreEmpty()
		=> _indexes.Products.GetCharacteristicValues(Criteria(), 999).Should().BeEmpty();

	[Fact]
	public async Task Provider_CountsValuesWithoutOwnFilter()
	{
		var result = await Provider().GetValuesAsync(
			Criteria() with
			{
				Attributes = Attributes(
					new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["M10"] },
					new CharacteristicSearchCriteria { CharacteristicId = 3000, Exists = false })
			},
			20,
			Token);

		result.Should().Equal(new CharacteristicValueFacet("M10", 1), new CharacteristicValueFacet("M12", 1));
	}

	[Fact]
	public async Task Values_AreGroupedByNormalizedValueAndFilterMatchesAllSpellings()
	{
		await _indexes.ProductWriter.ApplyUpdates(
			[
				ProductCoreUpdate.From(new ProductSnapshot { Id = 207, Sku = "B-207", Name = "Bolt", ProducerId = 43 }, DateTime.UtcNow),
				ProductCoreUpdate.From(new ProductSnapshot { Id = 208, Sku = "B-208", Name = "Bolt", ProducerId = 43 }, DateTime.UtcNow),
				ProductCharacteristicsUpdate.From(new ProductCharacteristicsSnapshot(207, [new(20, "м10")]), DateTime.UtcNow),
				ProductCharacteristicsUpdate.From(new ProductCharacteristicsSnapshot(208, [new(20, " m10 ")]), DateTime.UtcNow)
			],
			Token);
		_indexes.Sync();

		_indexes.Products.GetCharacteristicValues(Criteria(), 20)
			.Should()
			.Equal(new CharacteristicValueFacet("M10", 3), new CharacteristicValueFacet("M12", 2));
		_indexes.Products.Search(Criteria() with
			{
				Attributes = Attributes(new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["m10"] })
			})
			.Hits.Select(hit => hit.Document.Id)
			.Should()
			.BeEquivalentTo([201, 207, 208]);
	}

	private CatalogueCharacteristicsProvider Provider()
		=> new(_indexes.Products, new FusionCache(new FusionCacheOptions()));

	private static ProductAttributeCriteria Attributes(params CharacteristicSearchCriteria[] characteristics)
		=> new() { Characteristics = characteristics };

	private IReadOnlyList<CharacteristicFacet> Facets(ProductSearchCriteria criteria)
		=> _indexes.Products.GetCharacteristicFacets(criteria);

	private static ProductSearchCriteria Criteria(string query = "")
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = query,
				SkuModes = new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
				NameModes = new HashSet<SearchMatchType>()
			},
			Pagination = new Pagination(0, 20)
		};
}
