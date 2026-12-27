using FluentAssertions;
using Main.Modules.Product.Application.Interfaces.Services;
using Main.Modules.Product.Application.Models.Producer;
using MarketSources.Sources;

namespace Tests.ServicesTests;

public class ProducerLookupSourceResolutionTests
{
	[Theory]
	[InlineData(" Bosch ")]
	[InlineData("bosch")]
	[InlineData("BOSCH")]
	public void ResolveId_PrefersNormalizedSourceMapping(string name)
	{
		var lookup = CreateLookup(new ProducerSourceLookupKey(ArmtekMarketSource.SourceKey, "BOSCH"), 2);

		lookup.ResolveId(name, ArmtekMarketSource.SourceKey).Should().Be(2);
	}

	[Fact]
	public void ResolveId_DoesNotUseMappingFromAnotherSource()
	{
		var lookup = CreateLookup(new ProducerSourceLookupKey(ArmtekMarketSource.SourceKey, "BOSCH"), 2);

		lookup.ResolveId("Bosch", TmtrMarketSource.SourceKey).Should().Be(1);
	}

	[Theory]
	[InlineData("bosch")]
	[InlineData("Robert Bosch")]
	public void ResolveId_FallsBackToNormalizedProducerLookup(string producer)
	{
		var lookup = CreateLookup();

		lookup.ResolveId(producer, ArmtekMarketSource.SourceKey).Should().Be(1);
	}

	[Fact]
	public void ResolveId_ReturnsNullWhenProducerIsUnknown()
	{
		var lookup = CreateLookup();

		lookup.ResolveId("Unknown", ArmtekMarketSource.SourceKey).Should().BeNull();
	}

	private static IProducerLookup CreateLookup(ProducerSourceLookupKey? key = null, int producerId = 0)
	{
		IReadOnlyDictionary<ProducerSourceLookupKey, int> mappings = key is null
			? new Dictionary<ProducerSourceLookupKey, int>()
			: new Dictionary<ProducerSourceLookupKey, int>
			{
				[key.Value] = producerId
			};

		IProducerLookup lookup = new ProducerLookup(
			new Dictionary<string, int>
			{
				["BOSCH"] = 1
			},
			new Dictionary<string, int>
			{
				["ROBERT BOSCH"] = 1
			});

		return new SourceProducerLookup(lookup, mappings);
	}
}
