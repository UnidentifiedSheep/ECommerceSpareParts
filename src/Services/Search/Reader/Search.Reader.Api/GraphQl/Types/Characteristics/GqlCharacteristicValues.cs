using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicValues")]
public sealed record GqlCharacteristicValues
{
	[GraphQLName("characteristicId")]
	public required int CharacteristicId { get; init; }

	[GraphQLName("name")]
	public required string Name { get; init; }

	[GraphQLName("total")]
	public required long Total { get; init; }

	[GraphQLName("values")]
	[GraphQLNonNullType(false, false)]
	public required IReadOnlyCollection<GqlCharacteristicValue> Values { get; init; }
}
