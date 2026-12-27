using Bogus;
using Main.Entities.Product.Producer;
using MarketSources.Models;
using Tests.Abstractions;
using Tests.Stubs;

namespace Tests.DataBuilders;

public class ProducerSourceMappingBuilder(Faker faker) : BuilderBase<ProducerSourceMapping>(faker)
{
	private readonly HashSet<int> _producerIds = [];

	public IReadOnlyCollection<int> ProducerIds => _producerIds.AsReadOnly();

	public string? SourceProducerName { get; private set; }

	public MarketSourceKey? Source { get; private set; }

	public ProducerSourceMappingBuilder WithProducerId(int producerId)
	{
		_producerIds.Add(producerId);
		return this;
	}

	public ProducerSourceMappingBuilder WithProducerIds(IEnumerable<int> producerIds)
	{
		_producerIds.UnionWith(producerIds);
		return this;
	}

	public ProducerSourceMappingBuilder WithProducers(IEnumerable<Producer> producers)
	{
		_producerIds.UnionWith(producers.Select(p => p.Id));
		return this;
	}

	public ProducerSourceMappingBuilder WithSourceProducerName(string sourceProducerName)
	{
		SourceProducerName = sourceProducerName;
		return this;
	}

	public ProducerSourceMappingBuilder WithSource(MarketSourceKey source)
	{
		Source = source;
		return this;
	}

	public override ProducerSourceMapping Build()
		=> ProducerSourceMapping.Create(
			Faker.PickRandom<int>(_producerIds),
			SourceProducerName ?? Faker.Lorem.Letter(20),
			Source ?? Faker.PickRandom(MarketSourceRegistryStub.Keys));
}
