using FluentAssertions;
using Main.Modules.Product.Abstractions;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.Extensions.DependencyInjection;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Sku = Main.Entities.Product.Product.ValueObjects.Sku;

namespace Tests.HandlersTests.Products;

public sealed class ProductReferenceResolverTests : IntegrationTest
{
	public ProductReferenceResolverTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProducerTestContext>();

	[Fact]
	public async Task Resolve_ReturnsProductAndProducerIds()
	{
		var producer = GetContext<ProducerTestContext>().Producers[0];
		var product = await new ProductBuilder(Faker).WithProducerId(producer.Id)
			.WithSku(new Sku("AB-123"))
			.BuildAndAddToDb(Context, CancellationToken);
		var reference = new ProductReference(
			" ab 123 ",
			$" {producer.Name.ToLowerInvariant()} ",
			null);

		var result = await Resolver().ResolveAsync([reference], CancellationToken);

		var resolved = result.Should().ContainSingle().Which;
		resolved.ProductId.Should().Be(product.Id);
		resolved.ProducerId.Should().Be(producer.Id);
		resolved.Sku.Should().Be(reference.Sku);
		resolved.ProducerName.Should().Be(reference.ProducerName);
	}

	[Fact]
	public async Task Resolve_WithoutReferences_ReturnsEmpty()
		=> (await Resolver().ResolveAsync([], CancellationToken)).Should().BeEmpty();

	[Fact]
	public async Task GetMarketSourceReferences_WithoutIds_ReturnsEmpty()
		=> (await Resolver()
			.GetMarketSourceReferencesAsync(
				[],
				[ArmtekMarketSource.SourceKey],
				CancellationToken)).Should()
			.BeEmpty();

	[Fact]
	public async Task GetMarketSourceReferences_WithMapping_ReturnsMappedName()
	{
		var producer = GetContext<ProducerTestContext>().Producers[0];
		var product = await new ProductBuilder(Faker).WithProducerId(producer.Id)
			.WithSku(new Sku("AB-123"))
			.BuildAndAddToDb(Context, CancellationToken);
		await AddMappingAsync(producer.Id, ArmtekMarketSource.SourceKey, "Armtek name");

		var result = await Resolver()
			.GetMarketSourceReferencesAsync([product.Id], [ArmtekMarketSource.SourceKey], CancellationToken);

		result.Should()
			.Equal(
				new MarketSourceProductReference(
					product.Id,
					ArmtekMarketSource.SourceKey,
					product.Sku.NormalizedValue,
					"Armtek name",
					true));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task GetMarketSourceReferences_WithoutMappingForSource_ReturnsOwnName(bool mappedForAnotherSource)
	{
		var producer = GetContext<ProducerTestContext>().Producers[0];
		var product = await new ProductBuilder(Faker).WithProducerId(producer.Id)
			.WithSku(new Sku("AB-123"))
			.BuildAndAddToDb(Context, CancellationToken);
		if (mappedForAnotherSource)
			await AddMappingAsync(producer.Id, TmtrMarketSource.SourceKey, "Tmtr name");

		var result = await Resolver()
			.GetMarketSourceReferencesAsync([product.Id], [ArmtekMarketSource.SourceKey], CancellationToken);

		result.Should()
			.Equal(
				new MarketSourceProductReference(
					product.Id,
					ArmtekMarketSource.SourceKey,
					product.Sku.NormalizedValue,
					producer.Name,
					false));
	}

	[Fact]
	public async Task GetMarketSourceReferences_SeveralSources_ReturnsNameForEachSource()
	{
		var producer = GetContext<ProducerTestContext>().Producers[0];
		var product = await new ProductBuilder(Faker).WithProducerId(producer.Id)
			.BuildAndAddToDb(Context, CancellationToken);
		await AddMappingAsync(producer.Id, ArmtekMarketSource.SourceKey, "First name");
		await AddMappingAsync(producer.Id, ArmtekMarketSource.SourceKey, "Second name");

		var result = await Resolver()
			.GetMarketSourceReferencesAsync(
				[product.Id],
				[ArmtekMarketSource.SourceKey, TmtrMarketSource.SourceKey],
				CancellationToken);

		result.Select(x => (x.Source, x.SourceProducerName, x.IsMapped))
			.Should()
			.BeEquivalentTo(
			[
				(ArmtekMarketSource.SourceKey, "First name", true),
				(TmtrMarketSource.SourceKey, producer.Name, false)
			]);
	}

	[Fact]
	public async Task GetMarketSourceReferences_UnknownProduct_ReturnsEmpty()
		=> (await Resolver()
			.GetMarketSourceReferencesAsync(
				[int.MaxValue],
				[ArmtekMarketSource.SourceKey],
				CancellationToken)).Should()
			.BeEmpty();

	private Task AddMappingAsync(int producerId, MarketSourceKey source, string name)
		=> new ProducerSourceMappingBuilder(Faker).WithProducerId(producerId)
			.WithSource(source)
			.WithSourceProducerName(name)
			.BuildAndAddToDb(Context, CancellationToken);

	private IProductReferenceResolver Resolver()
		=> Scope.ServiceProvider.GetRequiredService<IProductReferenceResolver>();
}
