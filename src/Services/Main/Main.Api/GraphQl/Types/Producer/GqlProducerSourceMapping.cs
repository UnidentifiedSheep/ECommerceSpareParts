using HotChocolate;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;
using MarketSources.Models;

namespace Main.Api.GraphQl.Types.Producer;

[GraphQLName("ProducerSourceMapping")]
public record GqlProducerSourceMapping(
	[property: GraphQLIgnore]
	ProducerSourceMappingDto ProducerSource)
{
	[GraphQLName("id")]
	public int Id => ProducerSource.Id;

	[GraphQLName("source")]
	public MarketSourceKey Source => ProducerSource.Source;

	[GraphQLName("sourceProducerName")]
	public string SourceProducerName => ProducerSource.SourceProducerName;

	[GraphQLName("producer")]
	public GqlProducer Producer => new(ProducerSource.ProducerId);
}
