using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicFacet")]
public sealed record GqlCharacteristicFacet
{
	[GraphQLName("characteristic")]
	public required GqlCharacteristic Characteristic { get; init; }

	[GraphQLName("productCount")]
	public required long ProductCount { get; init; }

	[GraphQLName("numeric")]
	public GqlCharacteristicNumericRange? Numeric { get; init; }
}
