using Enums;
using FluentAssertions;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Events;
using Main.Modules.Product.Application.Lrts.ProducerSupplierMappingImport;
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
	ProducerSupplierMappingImportLrtTests : CsvLrtIntegrationTest<ProducerSupplierMappingImportLrt, ProducerSupplierMappingImportInputState, ProducerSupplierMappingImportState>
{
	public ProducerSupplierMappingImportLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProducerTestContext>();

	private ProducerTestContext TestContext => GetContext<ProducerTestContext>();

	[Fact]
	public async Task DifferentNamesForSameProducerAndSupplier_AreInserted()
	{
		var producer = TestContext.Producers[0];

		var execution = await ImportAsync(
			CsvRow(
				producer.Name,
				Supplier.Armtek,
				"Bosch"),
			CsvRow(
				producer.Name,
				Supplier.Armtek,
				"Bosch Automotive"));

		execution.ShouldSucceed();
		var mappings = await Context
			.Set<ProducerSupplierMapping>()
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
	public async Task ExistingSupplierName_IsNotRemappedToAnotherProducer()
	{
		var existing = await new ProducerSupplierMappingBuilder(Faker)
			.WithProducerId(TestContext.Producers[0].Id)
			.WithSupplier(Supplier.Armtek)
			.WithSupplierProducerName("Bosch")
			.BuildAndAddToDb(Context, CancellationToken);

		var execution = await ImportAsync(
			CsvRow(
				TestContext.Producers[1].Name,
				existing.Supplier,
				$" {existing.Name.ToUpperInvariant()} "));

		execution.ShouldSucceed();
		Context.ChangeTracker.Clear();
		var persisted = await Context.Set<ProducerSupplierMapping>()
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
				Supplier.Armtek,
				" Bosch "),
			CsvRow(
				producer.Name,
				Supplier.Armtek,
				"bOsCh"),
			CsvRow(
				"Unknown producer",
				Supplier.Armtek,
				"Unknown"),
			CsvRow(
				producer.Name,
				Supplier.Armtek,
				" "));

		execution.ShouldSucceed();
		var state = execution.State;
		state.Errors.Should().HaveCount(3);

		var mapping = await Context.Set<ProducerSupplierMapping>()
			.AsNoTracking()
			.SingleAsync(CancellationToken);
		mapping.Name.Should().Be("Bosch");
		mapping.NormalizedName.Should().Be("BOSCH");
	}

	private Task<LrtExecutionResult<ProducerSupplierMappingImportState>> ImportAsync(params string[] rows)
		=> ExecuteCsv(
			"Producer,Supplier,SupplierProducer",
			rows,
			fileName => new ProducerSupplierMappingImportInputState { FileName = fileName });
}
