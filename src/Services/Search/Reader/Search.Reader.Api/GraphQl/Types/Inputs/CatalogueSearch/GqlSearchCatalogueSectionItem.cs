using HotChocolate;
using Search.Reader.Api.GraphQl.Types.Highlights;

namespace Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch;

[GraphQLName("SearchCatalogueSectionItem")]
public record GqlSearchCatalogueSectionItem<T>
{
	[GraphQLName("item")]
	public required T Item { get; init; }

	[GraphQLName("highlights")]
	public required GqlHighlights? Highlights { get; init; }
}
