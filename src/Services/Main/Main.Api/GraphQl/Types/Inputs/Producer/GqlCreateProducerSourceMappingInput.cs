using HotChocolate;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;
using MarketSources.Models;

namespace Main.Api.GraphQl.Types.Inputs.Producer;

[GraphQLName("CreateProducerSourceMappingInput")]
public sealed record GqlCreateProducerSourceMappingInput
{
	[GraphQLName("producerId")]
	public required int ProducerId { get; init; }

	[GraphQLName("source")]
	public required MarketSourceKey Source { get; init; }

	[GraphQLName("sourceProducerName")]
	public required string SourceProducerName { get; init; }

	public NewProducerSourceMapping ToDto()
		=> new()
		{
			ProducerId = ProducerId,
			Source = Source,
			SourceProducerName = SourceProducerName
		};
}
