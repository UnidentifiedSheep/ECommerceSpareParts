using FluentAssertions;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Producer;
using Main.Modules.Product.Application.Commands.ProducerSourceMappings.CreateProducerSourceMapping;
using Main.Modules.Product.Application.Dtos.Producer.SourceMappings;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Tests.Abstractions.Test;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.HandlersTests.Producers;

public class CreateProducerSourceMappingTests : IntegrationTest
{
	public CreateProducerSourceMappingTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProducerTestContext>();

	private ProducerTestContext TestContext => GetContext<ProducerTestContext>();

	[Fact]
	public async Task CreateProducerSourceMapping_InvalidProducerId_ThrowsProducerNotFound()
	{
		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = int.MaxValue,
				Source = ArmtekMarketSource.SourceKey,
				SourceProducerName = Faker.Lorem.Letter(20)
			});

		var exception = await Assert.ThrowsAsync<DbValidationException>(async () =>
			await Mediator.Send(command, CancellationToken));

		Assert.IsType<ProducerNotFoundException>(exception.Failures[0].Error);
	}

	[Theory]
	[InlineData(" Bosch ")]
	[InlineData("bosch")]
	[InlineData("BOSCH")]
	public async Task
		CreateProducerSourceMapping_WithSameSourceNameAndSource_ThrowsMappingAlreadyExists(
			string duplicateName)
	{
		const string sourceProducerName = "Bosch";
		var existing = await new ProducerSourceMappingBuilder(Faker)
			.WithProducerId(TestContext.Producers[0].Id)
			.WithSource(ArmtekMarketSource.SourceKey)
			.WithSourceProducerName($"  {sourceProducerName}  ")
			.BuildAndAddToDb(Context, CancellationToken);

		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = TestContext.Producers[1].Id,
				Source = existing.Source,
				SourceProducerName = duplicateName
			});

		var exception =
			await Assert.ThrowsAsync<DbValidationException>(() => Mediator.Send(command, CancellationToken));
		exception.Failures
			.Should()
			.ContainSingle(failure => failure.Error is ProducersSourceMappingAlreadyExistsException);
	}

	[Fact]
	public async Task CreateProducerSourceMapping_WithSameProducerAndSourceButDifferentName_Succeeds()
	{
		var producer = TestContext.Producers[0];
		await new ProducerSourceMappingBuilder(Faker)
			.WithProducerId(producer.Id)
			.WithSource(ArmtekMarketSource.SourceKey)
			.WithSourceProducerName("Bosch")
			.BuildAndAddToDb(Context, CancellationToken);
		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = producer.Id,
				Source = ArmtekMarketSource.SourceKey,
				SourceProducerName = "Bosch Automotive"
			});

		await Mediator.Send(command, CancellationToken);

		var mappings = await Context
			.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.Where(x => x.ProducerId == producer.Id)
			.ToListAsync(CancellationToken);
		mappings.Should().HaveCount(2);
	}

	[Fact]
	public async Task SameNameForAnotherSource_IsAllowed()
	{
		var producerId = TestContext.Producers[0].Id;
		await new ProducerSourceMappingBuilder(Faker)
			.WithProducerId(producerId)
			.WithSource(ArmtekMarketSource.SourceKey)
			.WithSourceProducerName("Bosch")
			.BuildAndAddToDb(Context, CancellationToken);
		var otherSource = TmtrMarketSource.SourceKey;

		await Mediator.Send(
			new CreateProducerSourceMappingCommand(
				new NewProducerSourceMapping
				{
					ProducerId = producerId, Source = otherSource, SourceProducerName = " bosch "
				}),
			CancellationToken);

		(await Context.Set<ProducerSourceMapping>().CountAsync(CancellationToken)).Should().Be(2);
	}

	[Fact]
	public async Task CreateProducerSourceMapping_Normal_Succeeds()
	{
		var producer = TestContext.Producers[0];
		var sourceProducerName = $"  {Faker.Lorem.Letter(20)}  ";
		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = producer.Id,
				Source = ArmtekMarketSource.SourceKey,
				SourceProducerName = sourceProducerName
			});

		var result = await Mediator.Send(command, CancellationToken);

		result.ProducerSourceMapping.ProducerId.Should().Be(producer.Id);
		result.ProducerSourceMapping.Source.Should().Be(command.ProducerSourceMapping.Source);
		result.ProducerSourceMapping.SourceProducerName.Should().Be(sourceProducerName.Trim());

		var mapping = await Context.Set<ProducerSourceMapping>()
			.AsNoTracking()
			.SingleAsync(CancellationToken);

		mapping.Id.Should().Be(result.ProducerSourceMapping.Id);
		mapping.ProducerId.Should().Be(producer.Id);
		mapping.Source.Should().Be(command.ProducerSourceMapping.Source);
		mapping.Name.Should().Be(sourceProducerName.Trim());
		mapping.NormalizedName.Should().Be(sourceProducerName.Trim().ToUpperInvariant());
	}
}

public class CreateProducerSourceMappingValidationTests : ValidationTest<
	CreateProducerSourceMappingValidation, CreateProducerSourceMappingCommand>
{
	protected override CreateProducerSourceMappingValidation CreateValidator()
		=> new(MarketSourceRegistryStub.Create());

	[Theory]
	[InlineData("armtek")]
	[InlineData(OurWarehouseMarketSource.Name)]
	public async Task CreateProducerSourceMapping_UnavailableSource_FailsValidation(string source)
	{
		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = 1,
				Source = new MarketSourceKey(source),
				SourceProducerName = "Bosch"
			});

		var result = await ValidateAsync(command);
		result.ShouldHaveValidationErrorFor(x => x.ProducerSourceMapping.Source);
	}

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	public async Task CreateProducerSourceMapping_InvalidSourceProducerName_FailsValidation(
		string sourceProducerName)
	{
		var command = new CreateProducerSourceMappingCommand(
			new NewProducerSourceMapping
			{
				ProducerId = 1,
				Source = ArmtekMarketSource.SourceKey,
				SourceProducerName = sourceProducerName
			});

		var result = await ValidateAsync(command);
		result.ShouldHaveValidationErrorFor(x => x.ProducerSourceMapping.SourceProducerName);
	}
}
