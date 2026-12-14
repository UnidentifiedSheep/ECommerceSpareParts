using HotChocolate;
using Search.Enums;
using Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch.Criteria;

namespace Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch;

[GraphQLName("CatalogueProductFilterInput")]
public sealed record GqlCatalogueProductFilterInput
{
	[GraphQLName("query")]
	public string? Query { get; init; }

	[GraphQLName("skuModes")]
	public IReadOnlyCollection<SearchMatchType>? SkuModes { get; init; }

	[GraphQLName("nameModes")]
	public IReadOnlyCollection<SearchMatchType>? NameModes { get; init; }

	[GraphQLName("producerIds")]
	public IReadOnlyCollection<int>? ProducerIds { get; init; } = [];

	[GraphQLName("productGroupIds")]
	public IReadOnlyCollection<int>? ProductGroupIds { get; init; } = [];

	[GraphQLName("productCriteria")]
	public GqlProductSearchCriteriaInput? ProductCriteria { get; init; }
}
