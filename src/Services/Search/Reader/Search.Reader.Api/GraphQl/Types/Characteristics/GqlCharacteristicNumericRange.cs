using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicNumericRange")]
public sealed record GqlCharacteristicNumericRange
{
	[GraphQLName("min")]
	public required decimal Min { get; init; }

	[GraphQLName("max")]
	public required decimal Max { get; init; }
}
