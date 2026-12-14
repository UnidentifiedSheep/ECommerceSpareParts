using FluentAssertions;
using Moq;
using Search.Enums;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristics;

namespace Search.Reader.Tests.Handlers;

public sealed class GetCatalogueCharacteristicsHandlerTests
{
	private readonly Mock<ICatalogueCharacteristicsProvider> _provider = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Handle_BuildsCriteriaAndReturnsProviderResult()
	{
		IReadOnlyList<CharacteristicFacet> facets = [new CharacteristicFacet(10, 3, null)];
		ProductSearchCriteria? received = null;
		_provider
			.Setup(x => x.GetAsync(It.IsAny<ProductSearchCriteria>(), Token))
			.Callback<ProductSearchCriteria, CancellationToken>((criteria, _) => received = criteria)
			.ReturnsAsync(facets);
		var attributes = new ProductAttributeCriteria
		{
			Characteristics = [new CharacteristicSearchCriteria { CharacteristicId = 10, Values = ["M10"] }]
		};
		var skuModes = new HashSet<SearchMatchType> { SearchMatchType.StartsWith };
		var nameModes = new HashSet<SearchMatchType> { SearchMatchType.Exact };

		var result = await new GetCatalogueCharacteristicsHandler(_provider.Object).Handle(
			new GetCatalogueCharacteristicsQuery(" oil ", skuModes, nameModes, [42, 42, 7], [5, 5], attributes),
			Token);

		result.Should().BeSameAs(facets);
		received.Should().NotBeNull();
		received!.Text.Query.Should().Be("oil");
		received.Text.SkuModes.Should().BeSameAs(skuModes);
		received.Text.NameModes.Should().BeSameAs(nameModes);
		received.ProducerIds.Should().Equal(42, 7);
		received.ProductGroupIds.Should().Equal(5);
		received.Attributes.Should().BeSameAs(attributes);
	}

	[Fact]
	public async Task Handle_WithoutFilters_PassesUnfilteredCriteria()
	{
		ProductSearchCriteria? received = null;
		_provider
			.Setup(x => x.GetAsync(It.IsAny<ProductSearchCriteria>(), Token))
			.Callback<ProductSearchCriteria, CancellationToken>((criteria, _) => received = criteria)
			.ReturnsAsync([]);

		await new GetCatalogueCharacteristicsHandler(_provider.Object).Handle(
			new GetCatalogueCharacteristicsQuery(null, new HashSet<SearchMatchType>(), new HashSet<SearchMatchType>(), []),
			Token);

		received!.IsUnfiltered.Should().BeTrue();
	}
}
