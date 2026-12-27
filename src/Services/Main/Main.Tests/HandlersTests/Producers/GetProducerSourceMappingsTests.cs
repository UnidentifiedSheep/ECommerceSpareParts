using Application.Common.Models;
using FluentAssertions;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Queries.ProducerSourceMappings.GetProducerSourceMappings;
using MarketSources.Sources;
using Tests.Abstractions.Test;
using Tests.DataBuilders;
using Tests.TestContexts;

namespace Tests.HandlersTests.Producers;

public class GetProducerSourceMappingsTests(
	ReadScenarioFixture<GetProducerSourceMappingsTests.ProducerSourceMappingsScenario> fixture)
	: ReadScenarioTest<GetProducerSourceMappingsTests.ProducerSourceMappingsScenario>(fixture)
{
	[Fact]
	public async Task GetProducerSourceMappings_ByProducer_ReturnsOnlyProducerMappings()
	{
		var expected = Scenario.OtherProducerMapping;

		var result = await Mediator.Send(
			new GetProducerSourceMappingsQuery(
				expected.ProducerId,
				[],
				new Pagination(0, 10)),
			CancellationToken);

		result.Mappings.Should().ContainSingle();
		result.Mappings[0].Id.Should().Be(expected.Id);
		result.Mappings[0].ProducerId.Should().Be(expected.ProducerId);
		result.Mappings[0].Source.Should().Be(expected.Source);
		result.Mappings[0].SourceProducerName.Should().Be(expected.Name);
	}

	[Fact]
	public async Task GetProducerSourceMappings_BySource_ReturnsOnlyRequestedSources()
	{
		var expected = Scenario.ArmtekMapping;

		var result = await Mediator.Send(
			new GetProducerSourceMappingsQuery(
				expected.ProducerId,
				[ArmtekMarketSource.SourceKey],
				new Pagination(0, 10)),
			CancellationToken);

		result.Mappings.Should().ContainSingle();
		result.Mappings[0].Id.Should().Be(expected.Id);
		result.Mappings[0].Source.Should().Be(ArmtekMarketSource.SourceKey);
	}

	[Fact]
	public async Task GetProducerSourceMappings_WithPagination_ReturnsRequestedPage()
	{
		var result = await Mediator.Send(
			new GetProducerSourceMappingsQuery(
				Scenario.ArmtekMapping.ProducerId,
				[],
				new Pagination(0, 1)),
			CancellationToken);

		result.Mappings.Should().ContainSingle();
	}

	public sealed class ProducerSourceMappingsScenario : ReadScenario
	{
		public ProducerSourceMappingsScenario() => RegisterBasicContext<ProducerTestContext>();

		public ProducerSourceMapping ArmtekMapping { get; private set; } = null!;

		public ProducerSourceMapping OtherProducerMapping { get; private set; } = null!;

		protected override IEnumerable<object> Seed()
		{
			var producers = Get<ProducerTestContext>().Producers;
			ArmtekMapping = new ProducerSourceMappingBuilder(Faker)
				.WithProducerId(producers[0].Id)
				.WithSource(ArmtekMarketSource.SourceKey)
				.Build();
			var favoritMapping = new ProducerSourceMappingBuilder(Faker)
				.WithProducerId(producers[0].Id)
				.WithSource(FavoritPartsMarketSource.SourceKey)
				.Build();
			OtherProducerMapping = new ProducerSourceMappingBuilder(Faker)
				.WithProducerId(producers[1].Id)
				.WithSource(ArmtekMarketSource.SourceKey)
				.WithSourceProducerName("Armtek producer")
				.Build();
			return [ArmtekMapping, favoritMapping, OtherProducerMapping];
		}
	}
}

public class GetProducerSourceMappingsValidationTests : ValidationTest<GetProducerSourceMappingsValidation
	, GetProducerSourceMappingsQuery>
{
	[Fact]
	public async Task GetProducerSourceMappings_InvalidPagination_FailsValidation()
	{
		var query = new GetProducerSourceMappingsQuery(
			1,
			[],
			new Pagination(-1, 10));

		var result = await ValidateAsync(query);
		result.ShouldHaveValidationErrorFor("Pagination.Page");
	}
}
