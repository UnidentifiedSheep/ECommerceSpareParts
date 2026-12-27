using FluentAssertions;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Events;
using Main.Modules.Product.Application.Lrts.ProducerSourceMappingImport;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.Jobs;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.LrtsTests;

public sealed class
	ProducerSourceMappingImportLrtTests : CsvLrtIntegrationTest<ProducerSourceMappingImportLrt, ProducerSourceMappingImportInputState, ProducerSourceMappingImportState>
{
	public ProducerSourceMappingImportLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProducerTestContext>();

	private ProducerTestContext TestContext => GetContext<ProducerTestContext>();

	[Fact]
	public async Task DifferentNamesForSameProducerAndSource_AreInserted()
	{
		var producer = TestContext.Producers[0];

		var execution = await ImportAsync(
			CsvRow(
				producer.Name,
				ArmtekMarketSource.SourceKey,
				"Bosch"),
			CsvRow(
				producer.Name,
				ArmtekMarketSource.SourceKey,
				"Bosch Automotive"));

		execution.ShouldSucceed();
		var mappings = await Context
			.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.Where(x => x.ProducerId == producer.Id)
			.ToListAsync(CancellationToken);
		mappings.Should().HaveCount(2);
		((MessageBrokerStub)Scope.ServiceProvider.GetRequiredService<PublishEndpointAccessor>().Publisher)
			.PublishedMessagesOfType<ProducerLookupChangedEvent>()
			.Should()
			.NotBeEmpty();
	}

	[Fact]
	public async Task ExistingSourceName_IsNotRemappedToAnotherProducer()
	{
		var existing = await new ProducerSourceMappingBuilder(Faker)
			.WithProducerId(TestContext.Producers[0].Id)
			.WithSource(ArmtekMarketSource.SourceKey)
			.WithSourceProducerName("Bosch")
			.BuildAndAddToDb(Context, CancellationToken);

		var execution = await ImportAsync(
			CsvRow(
				TestContext.Producers[1].Name,
				existing.Source,
				$" {existing.Name.ToUpperInvariant()} "));

		execution.ShouldSucceed();
		Context.ChangeTracker.Clear();
		var persisted = await Context.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.SingleAsync(CancellationToken);
		persisted.ProducerId.Should().Be(existing.ProducerId);
	}

	[Fact]
	public async Task InvalidAndDuplicateRows_AreReported_AndValidMappingIsTrimmed()
	{
		var producer = TestContext.Producers[0];

		var execution = await ImportAsync(
			CsvRow(
				producer.Name,
				ArmtekMarketSource.SourceKey,
				" Bosch "),
			CsvRow(
				producer.Name,
				ArmtekMarketSource.SourceKey,
				"bOsCh"),
			CsvRow(
				"Unknown producer",
				ArmtekMarketSource.SourceKey,
				"Unknown"),
			CsvRow(
				producer.Name,
				ArmtekMarketSource.SourceKey,
				" "),
			CsvRow(
				producer.Name,
				"Unknown source",
				"Valeo"),
			CsvRow(
				producer.Name,
				OurWarehouseMarketSource.Name,
				"Valeo"));

		execution.ShouldSucceed();
		var state = execution.State;
		state.Errors.Should().HaveCount(5);

		var mapping = await Context.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.SingleAsync(CancellationToken);
		mapping.Name.Should().Be("Bosch");
		mapping.NormalizedName.Should().Be("BOSCH");
	}

	[Theory]
	[InlineData("Producer,Supplier,SupplierProducer")]
	[InlineData("ProducerName,SupplierName,SupplierProducerName")]
	[InlineData("ProducerName,Source,SourceProducerName")]
	public async Task OldAndNewHeaders_AreAccepted(string header)
	{
		var execution = await ImportWithHeaderAsync(
			header,
			CsvRow(
				TestContext.Producers[0].Name,
				ArmtekMarketSource.SourceKey,
				"Bosch"));

		execution.ShouldSucceed();
		(await Context.Set<ProducerSourceMapping>().CountAsync(CancellationToken)).Should().Be(1);
	}

	private Task<LrtExecutionResult<ProducerSourceMappingImportState>> ImportAsync(params string[] rows)
		=> ImportWithHeaderAsync("Producer,Source,SourceProducerName", rows);

	private Task<LrtExecutionResult<ProducerSourceMappingImportState>> ImportWithHeaderAsync(
		string header,
		params string[] rows)
		=> ExecuteCsv(
			header,
			rows,
			fileName => new ProducerSourceMappingImportInputState { FileName = fileName });
}
