using Application.Common.Interfaces.Repositories;
using FluentAssertions;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models.Pricing;
using Pricing.Application.Models.Pricing.PriceCandidates;
using Pricing.Entities.Enums;
using Pricing.Entities.Offers;
using Tests.Extensions;
using Tests.PricingTests.DataBuilders.Offers;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.PricingTests.HandlerTests.Pricing;

public class CalculateCandidatesHandlerTests : IntegrationTest
{
	public CalculateCandidatesHandlerTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	private int ProductId => GetContext<ProductTestContext>().Products[0].Id;

	private string StorageCode => GetContext<StorageTestContext>().Storages.First().Code;

	[Fact]
	public async Task Handle_WithCalculatedCandidate_PersistsAllConfigurationVersions()
	{
		var offer = await CreateOffer();
		var settingsVersion = Guid.NewGuid();
		var handler = CreateHandler(
			Result(
				"markup-v2",
				"appliers-v3",
				settingsVersion,
				[ScoredCandidate(offer)]));

		await handler.Handle(new CalculateCandidatesCommand(ProductId, StorageCode), CancellationToken.None);

		var option = await Context
			.Set<ProductPriceOption>()
			.AsNoTracking()
			.SingleAsync(x => x.PriceOfferId == offer.Id, CancellationToken);
		option.MarkupVersion.Should().Be("markup-v2");
		option.AppliersVersion.Should().Be("appliers-v3");
		option.PricingSettingsVersion.Should().Be(settingsVersion);
	}

	[Fact]
	public async Task Handle_WithExistingOption_UpdatesVersionsThroughUpsert()
	{
		var offer = await CreateOffer();
		await new ProductPriceOptionDataBuilder(Faker)
			.WithPriceOfferId(offer.Id)
			.WithVersions(
				"markup-v1",
				"appliers-v1",
				Guid.NewGuid())
			.BuildAndAddToDb(Context, CancellationToken);
		var updatedSettingsVersion = Guid.NewGuid();
		var handler = CreateHandler(
			Result(
				"markup-v2",
				"appliers-v2",
				updatedSettingsVersion,
				[ScoredCandidate(offer)]));

		await handler.Handle(new CalculateCandidatesCommand(ProductId, StorageCode), CancellationToken.None);

		var option = await Context
			.Set<ProductPriceOption>()
			.AsNoTracking()
			.SingleAsync(x => x.PriceOfferId == offer.Id, CancellationToken);
		option.MarkupVersion.Should().Be("markup-v2");
		option.AppliersVersion.Should().Be("appliers-v2");
		option.PricingSettingsVersion.Should().Be(updatedSettingsVersion);
	}

	[Fact]
	public async Task Handle_WithNoCalculatedCandidates_DoesNotDeleteExistingOptions()
	{
		var offer = await CreateOffer();
		var existingSettingsVersion = Guid.NewGuid();
		await new ProductPriceOptionDataBuilder(Faker)
			.WithPriceOfferId(offer.Id)
			.WithVersions(
				"markup-v1",
				"appliers-v1",
				existingSettingsVersion)
			.BuildAndAddToDb(Context, CancellationToken);
		var handler = CreateHandler(
			Result(
				"markup-v2",
				"appliers-v2",
				Guid.NewGuid(),
				[]));

		await handler.Handle(new CalculateCandidatesCommand(ProductId, StorageCode), CancellationToken.None);

		var option = await Context
			.Set<ProductPriceOption>()
			.AsNoTracking()
			.SingleAsync(x => x.PriceOfferId == offer.Id, CancellationToken);
		option.MarkupVersion.Should().Be("markup-v1");
		option.AppliersVersion.Should().Be("appliers-v1");
		option.PricingSettingsVersion.Should().Be(existingSettingsVersion);
	}

	[Fact]
	public async Task Handle_SourceThatIsNotOurSupplier_IsNotUsedForSale()
	{
		var supplierOffer = await CreateOffer();
		await new PriceOfferDataBuilder(Faker)
			.WithProductId(ProductId)
			.WithStorageCode(StorageCode)
			.WithSource(new MarketSourceKey("Competitor"))
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.BuildAndAddToDb(Context);
		var builder = new Mock<IPriceCandidateBuilder>();
		var handler = CreateHandler(Result("markup", "appliers", Guid.NewGuid(), []), builder);

		await handler.Handle(new CalculateCandidatesCommand(ProductId, StorageCode), CancellationToken.None);

		builder.Verify(x => x.Build(
			It.Is<IReadOnlyCollection<PriceOffer>>(offers => offers.Single().Id == supplierOffer.Id),
			StorageCode,
			It.IsAny<CancellationToken>()));
	}

	private CalculateCandidatesHandler CreateHandler(
		ProductPriceCalculationResult result,
		Mock<IPriceCandidateBuilder>? candidateBuilder = null)
	{
		var builder = candidateBuilder ?? new Mock<IPriceCandidateBuilder>();
		builder
			.Setup(x => x.Build(
				It.IsAny<IReadOnlyCollection<PriceOffer>>(),
				StorageCode,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync([]);

		var calculator = new Mock<IProductPriceCalculator>();
		calculator
			.Setup(x => x.CalculateAsync(
				It.IsAny<IReadOnlyCollection<PriceCandidate>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(result);

		return new CalculateCandidatesHandler(
			Scope.ServiceProvider.GetRequiredService<IReadRepository<PriceOffer, Guid>>(),
			calculator.Object,
			builder.Object,
			Scope.ServiceProvider.GetRequiredService<IProductPriceOptionRepository>(),
			MarketSourceRegistryStub.Create());
	}

	private Task<PriceOffer> CreateOffer()
		=> new PriceOfferDataBuilder(Faker)
			.WithProductId(ProductId)
			.WithStorageCode(StorageCode)
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.BuildAndAddToDb(Context);

	private static ProductPriceCalculationResult Result(
		string markupVersion,
		string appliersVersion,
		Guid settingsVersion,
		IReadOnlyCollection<CalculatedScoredPriceCandidate> candidates)
		=> new()
		{
			MarkupVersion = markupVersion,
			AppliersVersion = appliersVersion,
			PricingSettingsVersion = settingsVersion,
			Candidates = candidates
		};

	private static CalculatedScoredPriceCandidate ScoredCandidate(PriceOffer offer)
		=> new()
		{
			PriceOfferId = offer.Id,
			ProductId = offer.ProductId,
			StorageCode = offer.OfferForStorage!,
			Source = offer.Source,
			CurrencyId = offer.CurrencyId,
			Cost = offer.PurchasePrice,
			Price = offer.PurchasePrice * 1.2m,
			Markup = 0.2m,
			AvailableQuantity = offer.AvailableQuantity,
			DeliveryDays = 1,
			GuaranteedDeliveryDays = 2,
			DeliveryProbability = offer.DeliveryProbability,
			Score = 10m
		};
}
