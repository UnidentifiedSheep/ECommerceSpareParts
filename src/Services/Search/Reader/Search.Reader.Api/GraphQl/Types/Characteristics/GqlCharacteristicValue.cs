using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicValue")]
public sealed record GqlCharacteristicValue
{
	[GraphQLName("value")]
	public required string Value { get; init; }

	[GraphQLName("productCount")]
	public required long ProductCount { get; init; }
}
