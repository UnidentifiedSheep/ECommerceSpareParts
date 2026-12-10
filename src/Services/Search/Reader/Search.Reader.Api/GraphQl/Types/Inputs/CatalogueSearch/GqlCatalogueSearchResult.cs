using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch;

[GraphQLName("CatalogueSearchResult")]
public record GqlCatalogueSearchResult
{
	[GraphQLName("products")]
	public required GqlSearchCatalogueSection<GqlProduct> Products { get; init; }

	[GraphQLName("catalogues")]
	public required GqlSearchCatalogueSection<GqlCatalogueCandidate> Candidates { get; init; }
}
