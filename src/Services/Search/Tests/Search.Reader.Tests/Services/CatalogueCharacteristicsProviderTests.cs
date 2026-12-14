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
			Criteria() with { Attributes = new ProductAttributeCriteria() });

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
