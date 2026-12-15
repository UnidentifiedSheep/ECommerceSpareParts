using HotChocolate;
using HotChocolate.Types.Composite;
using Search.Reader.Application.Dtos.Characteristics;

namespace Search.Reader.Api.GraphQl.Types;

[GraphQLName("Characteristic")]
public sealed record GqlCharacteristic(
	[property: GraphQLIgnore]
	CharacteristicDto CharacteristicDto)
{
	[GraphQLName("id")]
	[Shareable]
	public int Id => CharacteristicDto.Id;

	[GraphQLName("name")]
	[Shareable]
	public string Name => CharacteristicDto.Name;

	[GraphQLName("normalizedName")]
	[Shareable]
	public string NormalizedName => CharacteristicDto.NormalizedName;
}
