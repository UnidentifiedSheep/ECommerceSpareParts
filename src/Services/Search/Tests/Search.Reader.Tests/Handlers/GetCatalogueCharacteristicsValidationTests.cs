using FluentAssertions;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristics;

namespace Search.Reader.Tests.Handlers;

public sealed class GetCatalogueCharacteristicsValidationTests
{
	private readonly GetCatalogueCharacteristicsValidation _validator = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Validate_WithoutFilters_ShouldSucceed()
		=> (await _validator.ValidateAsync(Query(), Token)).IsValid.Should().BeTrue();

	[Fact]
	public async Task Validate_WhenQueryIsTooLong_ShouldFail()
		=> (await _validator.ValidateAsync(Query(new string('a', 201)), Token))
			.Errors
			.Should()
			.Contain(error => error.PropertyName == nameof(GetCatalogueCharacteristicsQuery.Query));

	[Fact]
	public async Task Validate_WhenTextHasNoModes_ShouldFail()
		=> (await _validator.ValidateAsync(
				Query("oil") with { SkuModes = new HashSet<SearchMatchType>() },
				Token))
			.IsValid.Should()
			.BeFalse();

	[Fact]
	public async Task Validate_WhenTooManyProducers_ShouldFail()
		=> (await _validator.ValidateAsync(Query() with { ProducerIds = Enumerable.Range(1, 101).ToArray() }, Token))
			.Errors
			.Should()
			.Contain(error => error.PropertyName == nameof(GetCatalogueCharacteristicsQuery.ProducerIds));

	[Fact]
	public async Task Validate_WhenProductCriteriaIsInvalid_ShouldFail()
		=> (await _validator.ValidateAsync(
				Query() with
				{
					ProductCriteria = new ProductAttributeCriteria
					{
						Weight = new WeightSearchCriteria { Range = new RangeCriteria<decimal> { Gt = 10, Lt = 1 } }
					}
				},
				Token))
			.IsValid.Should()
			.BeFalse();

	private static GetCatalogueCharacteristicsQuery Query(string? text = null)
		=> new(
			text,
			new HashSet<SearchMatchType> { SearchMatchType.StartsWith },
			new HashSet<SearchMatchType>(),
			[]);
}
