using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Main.Modules.Product.Application.Dtos.Product;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("Characteristic")]
public record GqlCharacteristic(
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
