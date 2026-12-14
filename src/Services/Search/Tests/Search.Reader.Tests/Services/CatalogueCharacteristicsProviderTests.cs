using Application.Common.Models;
using FluentAssertions;
using Moq;
using Search.Enums;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Services;
using ZiggyCreatures.Caching.Fusion;

namespace Search.Reader.Tests.Services;

public sealed class CatalogueCharacteristicsProviderTests : IDisposable
{
	private static readonly IReadOnlyList<CharacteristicFacet> Facets = [new CharacteristicFacet(10, 3, null)];

	private readonly Mock<IProductSearchRepository> _repository = new();
	private readonly FusionCache _cache = new(new FusionCacheOptions());

	public CatalogueCharacteristicsProviderTests()
		=> _repository
			.Setup(x => x.GetCharacteristicFacets(It.IsAny<ProductSearchCriteria>()))
			.Returns(Facets);

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Unfiltered_IsComputedOnceAndCached()
	{
		var provider = CreateProvider();

		(await provider.GetAsync(Criteria(), Token)).Should().BeSameAs(Facets);
		(await provider.GetAsync(Criteria(" ", new HashSet<SearchMatchType> { SearchMatchType.Exact }), Token)).Should().BeSameAs(Facets);

		_repository.Verify(x => x.GetCharacteristicFacets(It.IsAny<ProductSearchCriteria>()), Times.Once);
	}

	[Theory]
	[MemberData(nameof(Filters))]
	public async Task AnyFilter_AlwaysGoesToRepository(ProductSearchCriteria criteria)
	{
		var provider = CreateProvider();

		await provider.GetAsync(criteria, Token);
		await provider.GetAsync(criteria, Token);

		_repository.Verify(x => x.GetCharacteristicFacets(criteria), Times.Exactly(2));
	}

	public static TheoryData<ProductSearchCriteria> Filters
		=> new(
			Criteria("oil"),
			Criteria() with { ProducerIds = [1] },
			Criteria() with { ProductGroupIds = [1] },
			Criteria() with { Attributes = new ProductAttributeCriteria { Weight = new WeightSearchCriteria { Range = new RangeCriteria<decimal> { Gt = 0 } } } });

	[Fact]
	public async Task EmptyAttributes_AreTreatedAsUnfiltered()
	{
		var provider = CreateProvider();

		await provider.GetAsync(Criteria() with { Attributes = new ProductAttributeCriteria() }, Token);
		await provider.GetAsync(Criteria(), Token);

		_repository.Verify(x => x.GetCharacteristicFacets(It.IsAny<ProductSearchCriteria>()), Times.Once);
	}

	[Fact]
	public async Task SelectedCharacteristic_IsCountedWithoutOwnFilter()
	{
		var filtered = Criteria("oil") with { Attributes = Characteristics(Range(10), Values(20)) };
		_repository
			.Setup(x => x.GetCharacteristicFacets(filtered))
			.Returns([Facet(10, 1, 50, 60), Facet(20, 1), Facet(30, 1)]);
		_repository
			.Setup(x => x.GetCharacteristicFacets(It.Is<ProductSearchCriteria>(criteria => Ids(criteria).SequenceEqual(new[] { 20 }))))
			.Returns([Facet(10, 5, 1, 100), Facet(20, 5)]);
		_repository
			.Setup(x => x.GetCharacteristicFacets(It.Is<ProductSearchCriteria>(criteria => Ids(criteria).SequenceEqual(new[] { 10 }))))
			.Returns([Facet(10, 1, 50, 60), Facet(20, 3)]);

		var result = await CreateProvider().GetAsync(filtered, Token);

		result.Should().Equal(Facet(10, 5, 1, 100), Facet(20, 3), Facet(30, 1));
	}

	[Fact]
	public async Task SelectedCharacteristic_MissingWithoutOwnFilter_IsRemoved()
	{
		var filtered = Criteria("oil") with { Attributes = Characteristics(Range(10)) };
		_repository.Setup(x => x.GetCharacteristicFacets(filtered)).Returns([Facet(10, 1, 50, 60)]);
		_repository
			.Setup(x => x.GetCharacteristicFacets(It.Is<ProductSearchCriteria>(criteria => criteria != filtered)))
			.Returns([Facet(30, 2)]);

		(await CreateProvider().GetAsync(filtered, Token)).Should().BeEmpty();
	}

	[Fact]
	public async Task ExcludedCharacteristic_DoesNotNeedSeparatePass()
	{
		var filtered = Criteria() with
		{
			Attributes = Characteristics(new CharacteristicSearchCriteria { CharacteristicId = 10, Exists = false })
		};

		await CreateProvider().GetAsync(filtered, Token);

		_repository.Verify(x => x.GetCharacteristicFacets(It.IsAny<ProductSearchCriteria>()), Times.Once);
	}

	[Fact]
	public async Task PassWithoutOnlyFilter_UsesUnfilteredCache()
	{
		var provider = CreateProvider();
		var filtered = Criteria() with { Attributes = Characteristics(Range(10)) };

		await provider.GetAsync(filtered, Token);
		await provider.GetAsync(filtered, Token);

		_repository.Verify(x => x.GetCharacteristicFacets(filtered), Times.Exactly(2));
		_repository.Verify(x => x.GetCharacteristicFacets(It.Is<ProductSearchCriteria>(criteria => criteria.IsUnfiltered)), Times.Once);
	}

	[Fact]
	public async Task Values_WithoutOtherFilters_AreCachedPerCharacteristic()
	{
		_repository
			.Setup(x => x.GetCharacteristicValues(It.IsAny<ProductSearchCriteria>(), It.IsAny<int>()))
			.Returns([new CharacteristicValueFacet("M10", 2), new CharacteristicValueFacet("M12", 1)]);
		var provider = CreateProvider();
		var ownFilterOnly = Criteria() with { Attributes = Characteristics(Values(20)) };

		await provider.GetValuesAsync(Criteria(), 20, Token);
		await provider.GetValuesAsync(ownFilterOnly, 20, Token);
		await provider.GetValuesAsync(Criteria(), 30, Token);

		_repository.Verify(x => x.GetCharacteristicValues(It.Is<ProductSearchCriteria>(c => c.IsUnfiltered), 20), Times.Once);
		_repository.Verify(x => x.GetCharacteristicValues(It.Is<ProductSearchCriteria>(c => c.IsUnfiltered), 30), Times.Once);
	}

	[Fact]
	public async Task Values_WithOtherFilters_KeepThemAndDropOwnFilter()
	{
		ProductSearchCriteria? received = null;
		_repository
			.Setup(x => x.GetCharacteristicValues(It.IsAny<ProductSearchCriteria>(), 20))
			.Callback<ProductSearchCriteria, int>((criteria, _) => received = criteria)
			.Returns([
				new CharacteristicValueFacet("M10", 3),
				new CharacteristicValueFacet("M12", 2),
				new CharacteristicValueFacet("M8", 1)
			]);

		var result = await CreateProvider().GetValuesAsync(
			Criteria("oil") with { Attributes = Characteristics(Range(10), Values(20)) },
			20,
			Token);

		Ids(received!).Should().Equal(10);
		received!.Text.Query.Should().Be("oil");
		result.Should()
			.Equal(
				new CharacteristicValueFacet("M10", 3),
				new CharacteristicValueFacet("M12", 2),
				new CharacteristicValueFacet("M8", 1));
	}

	private static ProductAttributeCriteria Characteristics(params CharacteristicSearchCriteria[] items)
		=> new() { Characteristics = items };

	private static CharacteristicSearchCriteria Range(int id)
		=> new() { CharacteristicId = id, NumericRange = new RangeCriteria<decimal> { Gte = 50 } };

	private static CharacteristicSearchCriteria Values(int id)
		=> new() { CharacteristicId = id, Values = ["M10"] };

	private static int[] Ids(ProductSearchCriteria criteria)
		=> criteria.Attributes?.Characteristics.Select(item => item.CharacteristicId).ToArray() ?? [];

	private static CharacteristicFacet Facet(int id, long count, decimal? min = null, decimal? max = null)
		=> new(id, count, min is { } low && max is { } high ? new CharacteristicNumericRange(low, high) : null);

	public void Dispose() => _cache.Dispose();

	private CatalogueCharacteristicsProvider CreateProvider() => new(_repository.Object, _cache);

	private static ProductSearchCriteria Criteria(string query = "", IReadOnlySet<SearchMatchType>? nameModes = null)
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = query,
				SkuModes = new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
				NameModes = nameModes ?? new HashSet<SearchMatchType>()
			},
			Pagination = new Pagination(0, 0)
		};
}
