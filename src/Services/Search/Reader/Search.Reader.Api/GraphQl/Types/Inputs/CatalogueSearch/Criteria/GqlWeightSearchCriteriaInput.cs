using Enums.Units;
using HotChocolate;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch.Criteria;

[GraphQLName("ProductWeightCriteriaInput")]
public sealed record GqlWeightSearchCriteriaInput
{
	[GraphQLName("range")]
	public required GqlNumericRangeInput Range { get; init; }

	[GraphQLName("unit")]
	public required WeightUnit Unit { get; init; }

	public WeightSearchCriteria ToCriteria() => new() { Range = Range, Unit = Unit };
}
