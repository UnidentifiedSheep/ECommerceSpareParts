using Bogus;
using Main.Entities.Product.Product.Enrichment;
using MarketSources.Models;
using Tests.Abstractions;
using Tests.Stubs;
using Sku = Main.Entities.Product.Product.ValueObjects.Sku;

namespace Tests.DataBuilders;

public sealed class SupplierProductBuilder(Faker faker) : BuilderBase<SupplierProduct>(faker)
{
	public string? Sku { get; private set; }

	public string? Producer { get; private set; }

	public MarketSourceKey? Supplier { get; private set; }

	public int NamesCount { get; private set; }

	public SupplierProductBuilder WithSku(string sku)
	{
		Sku = sku;
		return this;
	}

	public SupplierProductBuilder WithProducer(string producer)
	{
		Producer = producer;
		return this;
	}

	public SupplierProductBuilder WithSupplier(MarketSourceKey supplier)
	{
		Supplier = supplier;
		return this;
	}

	public SupplierProductBuilder WithNamesCount(int namesCount)
	{
		NamesCount = namesCount < 0 ? 0 : namesCount;
		return this;
	}

	public override SupplierProduct Build()
	{
		var product = SupplierProduct.Create(
			new Sku(Sku ?? Faker.Random.AlphaNumeric(12)),
			Producer ?? Faker.Company.CompanyName(),
			Supplier ?? Faker.PickRandom(MarketSourceRegistryStub.Keys));

		for (var i = 0; i < NamesCount; i++)
			product.AddName(Faker.Lorem.Letter(40));

		return product;
	}
}
