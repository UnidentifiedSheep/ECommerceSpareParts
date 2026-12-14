using HotChocolate;
using HotChocolate.Types.Composite;

namespace Search.Reader.Api.GraphQl.Types;

[GraphQLName("Characteristic")]
public record GqlCharacteristic(
	[property: GraphQLName("id")]
	[property: Shareable]
	int Id);
