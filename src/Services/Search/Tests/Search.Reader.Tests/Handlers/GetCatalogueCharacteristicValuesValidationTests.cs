using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristicValues;

namespace Search.Reader.Tests.Handlers;

public sealed class GetCatalogueCharacteristicValuesValidationTests
{
	private readonly GetCatalogueCharacteristicValuesValidation _validator = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Validate_ValidQuery_ShouldSucceed()
		=> (await _validator.ValidateAsync(Query(), Token)).IsValid.Should().BeTrue();

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public async Task Validate_WhenCharacteristicIdIsNotPositive_ShouldFail(int characteristicId)
		=> (await _validator.ValidateAsync(Query() with { CharacteristicId = characteristicId }, Token))
			.Errors
			.Should()
			.Contain(error => error.PropertyName == nameof(GetCatalogueCharacteristicValuesQuery.CharacteristicId));

	[Fact]
	public async Task Validate_SharedFilterRulesApply()
		=> (await _validator.ValidateAsync(Query() with { Query = new string('a', 201) }, Token))
			.Errors
			.Should()
			.Contain(error => error.PropertyName == nameof(GetCatalogueCharacteristicValuesQuery.Query));

	private static GetCatalogueCharacteristicValuesQuery Query()
		=> new(
			20,
			null,
			new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
			new HashSet<SearchMatchType>(),
			[]);
}
