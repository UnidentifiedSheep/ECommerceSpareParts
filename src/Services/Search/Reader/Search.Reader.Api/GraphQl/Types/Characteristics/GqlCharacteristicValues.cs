using HotChocolate;

namespace Search.Reader.Api.GraphQl.Types.Characteristics;

[GraphQLName("CharacteristicValues")]
public sealed record GqlCharacteristicValues
{
	[GraphQLName("characteristic")]
	public required GqlCharacteristic Characteristic { get; init; }

	[GraphQLName("total")]
	public required long Total { get; init; }

	[GraphQLName("values")]
	[GraphQLNonNullType(false, false)]
	public required IReadOnlyCollection<GqlCharacteristicValue> Values { get; init; }
}
