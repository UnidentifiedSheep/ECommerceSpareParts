using HotChocolate;

namespace Main.Api.GraphQl.Types.Inputs.Product;

[GraphQLName("MergeProductsInput")]
public record GqlMergeProductsInput
{
	[GraphQLName("sourceId")]
	public required int SourceId { get; init; }

	[GraphQLName("targetId")]
	public required int TargetId { get; init; }

	[GraphQLName("notify")]
	public bool Notify { get; init; }
}
