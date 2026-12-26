using Bogus;
using Main.Entities.Product.Producer;
using MarketSources.Models;
using Tests.Abstractions;
using Tests.Stubs;

namespace Tests.DataBuilders;

public class ProducerSupplierMappingBuilder(Faker faker) : BuilderBase<ProducerSupplierMapping>(faker)
{
	private readonly HashSet<int> _producerIds = [];

	public IReadOnlyCollection<int> ProducerIds => _producerIds.AsReadOnly();

	public string? SupplierProducerName { get; private set; }

	public MarketSourceKey? Supplier { get; private set; }

	public ProducerSupplierMappingBuilder WithProducerId(int producerId)
	{
		_producerIds.Add(producerId);
		return this;
	}

	public ProducerSupplierMappingBuilder WithProducerIds(IEnumerable<int> producerIds)
	{
		_producerIds.UnionWith(producerIds);
		return this;
	}

	public ProducerSupplierMappingBuilder WithProducers(IEnumerable<Producer> producers)
	{
		_producerIds.UnionWith(producers.Select(p => p.Id));
		return this;
	}

	public ProducerSupplierMappingBuilder WithSupplierProducerName(string supplierProducerName)
	{
		SupplierProducerName = supplierProducerName;
		return this;
	}

	public ProducerSupplierMappingBuilder WithSupplier(MarketSourceKey supplier)
	{
		Supplier = supplier;
		return this;
	}

	public override ProducerSupplierMapping Build()
		=> ProducerSupplierMapping.Create(
			Faker.PickRandom<int>(_producerIds),
			SupplierProducerName ?? Faker.Lorem.Letter(20),
			Supplier ?? Faker.PickRandom(MarketSourceRegistryStub.Keys));
}
