using FluentAssertions;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Commands.ProducerSourceMappings;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.HandlersTests.Producers;

public class DeleteProducerSourceMappingTests : IntegrationTest
{
	private int _mappingId;

	public DeleteProducerSourceMappingTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProducerTestContext>();

	public override async ValueTask InitializeAsync()
	{
		await base.InitializeAsync();
		var mapping = await new ProducerSourceMappingBuilder(Faker)
			.WithProducerId(GetContext<ProducerTestContext>().Producers[0].Id)
			.WithSource(ArmtekMarketSource.SourceKey)
			.BuildAndAddToDb(Context);

		_mappingId = mapping.Id;
	}

	[Fact]
	public async Task DeleteProducerSourceMapping_InvalidId_ThrowsProducerSourceMappingNotFound()
	{
		var command = new DeleteProducerSourceMappingCommand(int.MaxValue);

		await Assert.ThrowsAsync<ProducersSourceMappingNotFoundException>(async () =>
			await Mediator.Send(command, CancellationToken));
	}

	[Fact]
	public async Task DeleteProducerSourceMapping_Normal_Succeeds()
	{
		var command = new DeleteProducerSourceMappingCommand(_mappingId);

		var act = () => Mediator.Send(command);

		await act.Should().NotThrowAsync();

		var mappings = await Context.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.ToListAsync(CancellationToken);
		mappings.Should().HaveCount(0);
	}
}
