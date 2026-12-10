using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Highlights;

[GraphQLName("Highlight")]
public record GqlHighlight(
	[property: GraphQLName("field")]
	string Field,
	[property: GraphQLName("fragments")]
	IReadOnlyCollection<string> Fragments);
