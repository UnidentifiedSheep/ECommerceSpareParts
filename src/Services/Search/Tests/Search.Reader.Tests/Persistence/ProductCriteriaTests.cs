using Application.Common.Models;
using Contracts.Products;
using Enums.Units;
using FluentAssertions;
using Search.Entities;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Queries.Search.Catalogue;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class ProductCriteriaTests : IAsyncLifetime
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
					new() { Id = 101, Sku = "OIL-101", Name = "Oil filter", ProducerId = 42, ProductGroupId = 7 },
					new() { Id = 102, Sku = "AIR-102", Name = "Air filter", ProducerId = 42, ProductGroupId = 7 },
					new() { Id = 103, Sku = "FUEL-103", Name = "Fuel filter", ProducerId = 43, ProductGroupId = 8 },
					new() { Id = 105, IsDeleted = true }
				}.Select(ProductFieldUpdate (product) => ProductCoreUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductCharacteristicsSnapshot[]
				{
					new(101, [new(10, "12.5"), new(20, "M10"), new(30, "steel"), new(40, "-20")]),
					new(102, [new(10, "100"), new(20, "M12"), new(99, "12.5")]),
					new(103, [new(10, "not a number"), new(20, "M12")]),
					new(104, [new(10, "12.5"), new(20, "M10")]),
					new(105, [new(10, "12.5"), new(20, "M10")])
				}.Select(ProductFieldUpdate (product) => ProductCharacteristicsUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductDimensionsSnapshot[]
				{
					new(101, new ProductDimensionsData(10, 20, 30, DimensionUnit.Millimeter)),
					new(102, new ProductDimensionsData(2, 2, 3, DimensionUnit.Centimeter))
				}.Select(ProductFieldUpdate (product) => ProductDimensionsUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		await writer.ApplyUpdates(
			new ProductWeightSnapshot[]
				{
					new(101, new ProductWeightData(2000, WeightUnit.Gram)),
					new(102, new ProductWeightData(3, WeightUnit.Kilogram))
				}.Select(ProductFieldUpdate (product) => ProductWeightUpdate.From(product, updatedAt))
				.ToArray(),
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public async Task Characteristics_UseAndAcrossIdsAndOrWithinValuesWithoutMatchingAnotherCharacteristic()
		=> (await Find(new ProductAttributeCriteria
			{
				Characteristics =
				[
					new CharacteristicSearchCriteria
					{
						CharacteristicId = 10,
						NumericRange = new RangeCriteria<decimal> { Gte = 10, Lte = 20 }
					},
					new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["M10", "M12"] }
				]
			}))
			.Should()
			.Equal(101);

	[Fact]
	public async Task Values_MatchAnySelectedValueAndKeepPartialAndDeletedProductsHidden()
	{
		(await Find(Characteristic(new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["M10", "M12"] })))
			.Should()
			.Equal(101, 102, 103);
		(await Find(Characteristic(new CharacteristicSearchCriteria { CharacteristicId = 10, Values = ["not a number"] })))
			.Should()
			.Equal(103);
	}

	[Theory]
	[InlineData(false, false, "101,102")]
	[InlineData(true, false, "102")]
	[InlineData(false, true, "101")]
	[InlineData(true, true, "")]
	public async Task NumericRanges_RespectInclusiveAndExclusiveBounds(
		bool lowerExclusive,
		bool upperExclusive,
		string expected)
	{
		var ids = await Find(Characteristic(new CharacteristicSearchCriteria
		{
			CharacteristicId = 10,
			NumericRange = new RangeCriteria<decimal>
			{
				Gt = lowerExclusive ? 12.5m : null,
				Gte = lowerExclusive ? null : 12.5m,
				Lt = upperExclusive ? 100m : null,
				Lte = upperExclusive ? null : 100m
			}
		}));

		string.Join(",", ids).Should().Be(expected);
	}

	[Fact]
	public async Task OneSidedRange_SupportsNegativeValuesAndExcludesMissingAndNonnumericValues()
	{
		(await Find(Characteristic(new CharacteristicSearchCriteria
			{
				CharacteristicId = 40,
				NumericRange = new RangeCriteria<decimal> { Lt = 0 }
			})))
			.Should()
			.Equal(101);
		(await Find(Characteristic(new CharacteristicSearchCriteria
			{
				CharacteristicId = 10,
				NumericRange = new RangeCriteria<decimal> { Lte = 12.5m }
			})))
			.Should()
			.Equal(101);
	}

	[Fact]
	public async Task ExistsFlag_IncludesOrExcludesProductsWithTheCharacteristic()
	{
		(await Find(Characteristic(new CharacteristicSearchCriteria { CharacteristicId = 30, Exists = false })))
			.Should()
			.Equal(102, 103);
		(await Find(Characteristic(new CharacteristicSearchCriteria { CharacteristicId = 30, Exists = true })))
			.Should()
			.Equal(101);
	}

	[Fact]
	public async Task MeasurementRanges_NormalizeUnitsAndPreserveExactBoundaries()
	{
		(await Find(new ProductAttributeCriteria
			{
				Weight = new WeightSearchCriteria
				{
					Unit = WeightUnit.Gram,
					Range = new RangeCriteria<decimal> { Gte = 2000, Lte = 2000 }
				},
				Dimensions = new DimensionsSearchCriteria
				{
					Unit = DimensionUnit.Millimeter,
					Length = new RangeCriteria<decimal> { Gte = 10, Lte = 10 },
					Width = new RangeCriteria<decimal> { Gte = 20, Lte = 20 },
					Height = new RangeCriteria<decimal> { Gte = 30, Lte = 30 },
					Volume = new RangeCriteria<decimal> { Gte = 6000, Lte = 6000 }
				}
			}))
			.Should()
			.Equal(101);
		(await Find(new ProductAttributeCriteria
			{
				Weight = new WeightSearchCriteria
				{
					Unit = WeightUnit.Kilogram,
					Range = new RangeCriteria<decimal> { Gte = 2, Lte = 2 }
				},
				Dimensions = new DimensionsSearchCriteria
				{
					Unit = DimensionUnit.Centimeter,
					Length = new RangeCriteria<decimal> { Gte = 1, Lte = 1 }
				}
			}))
			.Should()
			.Equal(101);
	}

	[Fact]
	public async Task MissingMeasurements_DoNotMatchARange()
	{
		(await Find(new ProductAttributeCriteria
			{
				Weight = new WeightSearchCriteria { Range = new RangeCriteria<decimal> { Gte = 0 } }
			}))
			.Should()
			.Equal(101, 102);
		(await Find(new ProductAttributeCriteria
			{
				Dimensions = new DimensionsSearchCriteria { Length = new RangeCriteria<decimal> { Gt = 0 } }
			}))
			.Should()
			.Equal(101, 102);
	}

	[Fact]
	public async Task CharacteristicsAndText_CombineWithAnd()
	{
		var criteria = Characteristic(new CharacteristicSearchCriteria { CharacteristicId = 20, Values = ["M10"] });

		(await Find(criteria)).Should().Equal(101);
		(await Find(criteria, "Oil")).Should().Equal(101);
		(await Find(criteria, "Air")).Should().BeEmpty();
	}

	[Fact]
	public async Task VeryLargeMeasurementBound_DoesNotOverflowDuringNormalization()
		=> (await Find(new ProductAttributeCriteria
			{
				Weight = new WeightSearchCriteria
				{
					Unit = WeightUnit.Tonne,
					Range = new RangeCriteria<decimal> { Gte = decimal.MaxValue }
				}
			}))
			.Should()
			.BeEmpty();

	[Fact]
	public async Task ProducerAndGroupFilters_AreAppliedTogether()
	{
		var result = await _indexes.CatalogueHandler.Handle(
			Query(null, null) with { ProducerIds = [42], ProductGroupIds = [7, 8] },
			Token);

		result.Products.Items.Select(product => product.Id).Order().Should().Equal(101, 102);
	}

	[Fact]
	public async Task ProductCriteria_DoNotFilterCatalogueCandidates()
	{
		await _indexes.CandidateWriter.Upsert(
			[
				new CatalogueCandidate
				{
					Id = Guid.NewGuid(),
					Sku = "CAND-1",
					NormalizedSku = "cand1",
					ProducerId = 42,
					MappedProductId = null,
					Names = ["Candidate"]
				}
			],
			Token);
		_indexes.Sync();

		var result = await _indexes.CatalogueHandler.Handle(
			Query(
				null,
				new ProductAttributeCriteria
				{
					Weight = new WeightSearchCriteria { Range = new RangeCriteria<decimal> { Gt = 1000 } }
				}) with
			{
				Targets = new HashSet<SearchTarget> { SearchTarget.Products, SearchTarget.CatalogueCandidates }
			},
			Token);

		result.Products.Total.Should().Be(0);
		result.SearchInCatalogueCandidates.Total.Should().Be(1);
	}

	private async Task<int[]> Find(ProductAttributeCriteria criteria, string? query = null)
	{
		var result = await _indexes.CatalogueHandler.Handle(Query(query, criteria), Token);
		return result.Products.Items.Select(product => product.Id).Order().ToArray();
	}

	private static SearchInCatalogueQuery Query(string? query, ProductAttributeCriteria? criteria)
		=> new(
			query,
			new HashSet<SearchTarget> { SearchTarget.Products },
			new HashSet<SearchMatchType>(),
			string.IsNullOrEmpty(query)
				? new HashSet<SearchMatchType>()
				: new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
			[],
			new Pagination(0, 20),
			[],
			[],
			ProductCriteria: criteria);

	private static ProductAttributeCriteria Characteristic(CharacteristicSearchCriteria criteria)
		=> new() { Characteristics = [criteria] };
}
