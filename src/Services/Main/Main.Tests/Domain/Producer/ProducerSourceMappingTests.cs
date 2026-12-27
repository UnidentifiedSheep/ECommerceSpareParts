using FluentAssertions;
using Main.Entities.Product.Producer;
using MarketSources.Sources;

namespace Tests.Domain.Producer;

public sealed class ProducerSourceMappingTests
{
	[Theory]
	[InlineData(
		"  Bosch  ",
		"Bosch",
		"BOSCH")]
	[InlineData(
		" Robert Bosch ",
		"Robert Bosch",
		"ROBERT BOSCH")]
	[InlineData(
		" производитель ",
		"производитель",
		"ПРОИЗВОДИТЕЛЬ")]
	public void Create_PreservesSourceNameAndNormalizesLookupName(
		string input,
		string original,
		string normalized)
	{
		var mapping = ProducerSourceMapping.Create(
			1,
			input,
			ArmtekMarketSource.SourceKey);

		mapping.Name.Should().Be(original);
		mapping.NormalizedName.Should().Be(normalized);
	}
}
