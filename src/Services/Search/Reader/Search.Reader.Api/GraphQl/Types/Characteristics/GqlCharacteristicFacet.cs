using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicFacet")]
public sealed record GqlCharacteristicFacet
{
	[GraphQLName("characteristicId")]
	public required int CharacteristicId { get; init; }

	[GraphQLName("name")]
	public required string Name { get; init; }

	[GraphQLName("productCount")]
	public required long ProductCount { get; init; }

	[GraphQLName("numeric")]
	public GqlCharacteristicNumericRange? Numeric { get; init; }
}
