using FluentAssertions;
using Moq;
using Search.Entities;
using Search.Reader.Application.Projections;
using Search.Enums;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristicValues;

namespace Search.Reader.Tests.Handlers;

public sealed class GetCatalogueCharacteristicValuesHandlerTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	private readonly Mock<ICatalogueCharacteristicsProvider> _provider = new();
	private readonly Mock<ICharacteristicRepository> _characteristics = new();

	public GetCatalogueCharacteristicValuesHandlerTests()
		=> _characteristics.Setup(x => x.GetAll())
			.Returns(new Dictionary<int, Characteristic>
			{
				[20] = new() { Id = 20, Name = "Thread", NormalizedName = "thread" }
			});

	[Fact]
	public async Task Handle_PassesCriteriaAndCharacteristic()
	{
		IReadOnlyList<CharacteristicValueFacet> values = [new CharacteristicValueFacet("M10", 1)];
		ProductSearchCriteria? received = null;
		_provider
			.Setup(x => x.GetValuesAsync(It.IsAny<ProductSearchCriteria>(), 20, Token))
			.Callback<ProductSearchCriteria, int, CancellationToken>((criteria, _, _) => received = criteria)
			.ReturnsAsync(values);

		var result = await Handle(Query(" oil ") with { ProducerIds = [42, 42] });

		result.Characteristic.Name.Should().Be("Thread");
		result.Total.Should().Be(1);
		result.Values.Should().Equal(values);
		received!.Text.Query.Should().Be("oil");
		received.ProducerIds.Should().Equal(42);
	}

	[Fact]
	public async Task Handle_LimitsValuesButKeepsTotal()
	{
		var values = Enumerable.Range(0, CatalogueSearchDefaults.MaxCharacteristicValues + 1)
			.Select(i => new CharacteristicValueFacet($"v{i}", 1))
			.ToArray();
		_provider
			.Setup(x => x.GetValuesAsync(It.IsAny<ProductSearchCriteria>(), 20, Token))
			.ReturnsAsync(values);

		var result = await Handle(Query());

		result.Total.Should().Be(CatalogueSearchDefaults.MaxCharacteristicValues + 1);
		result.Values.Should().Equal(values.Take(CatalogueSearchDefaults.MaxCharacteristicValues));
	}

	[Fact]
	public async Task Handle_WithoutName_UsesPlaceholder()
	{
		_characteristics.Setup(x => x.GetAll()).Returns(new Dictionary<int, Characteristic>());
		_provider
			.Setup(x => x.GetValuesAsync(It.IsAny<ProductSearchCriteria>(), 20, Token))
			.ReturnsAsync([]);

		var characteristic = (await Handle(Query())).Characteristic;

		(characteristic.Id, characteristic.Name, characteristic.NormalizedName).Should().Be((20, "#20", "#20"));
	}

	private Task<GetCatalogueCharacteristicValuesResult> Handle(GetCatalogueCharacteristicValuesQuery query)
		=> new GetCatalogueCharacteristicValuesHandler(_provider.Object, _characteristics.Object, new CharacteristicDtoProjectionProvider()).Handle(query, Token);

	private static GetCatalogueCharacteristicValuesQuery Query(string? text = null)
		=> new(
			20,
			text,
			new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
			new HashSet<SearchMatchType>(),
			[]);
}
