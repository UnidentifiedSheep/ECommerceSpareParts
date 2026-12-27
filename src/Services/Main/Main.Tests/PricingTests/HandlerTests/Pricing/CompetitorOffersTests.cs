using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Services;
using Application.Common.Models;
using Application.Common.Querying;
using FluentAssertions;
using Integrations.MarketSource.Models;
using Main.Entities.Logistics.Statistics;
using Main.Entities.Product.Producer;
using Main.Entities.Product.Product;
using Main.Modules.Currency.Abstractions.Interfaces;
using Main.Modules.Product.Abstractions.Events;
using MarketSources.Enums;
using MarketSources.Models;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Events;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Application.Models.Jobs;
using Pricing.Application.Queries.Pricing;
using Pricing.Entities.Offers;
using Tests.Extensions;
using Tests.PricingTests.DataBuilders.Offers;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.PricingTests.HandlerTests.Pricing;

public sealed class CompetitorOffersTests : IntegrationTest
{
	private static readonly MarketSourceKey Source = new("Competitor");

	public CompetitorOffersTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	private int ProductId => GetContext<ProductTestContext>().Products[0].Id;

	private string StorageCode => GetContext<StorageTestContext>().Storages.First().Code;

	private int CurrencyId => GetContext<CurrencyTestContext>().Currencies[0].Id;

	private string CurrencyCode => GetContext<CurrencyTestContext>().Currencies[0].Code;

	private MessageBrokerStub Broker
		=> (MessageBrokerStub)Scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

	[Fact]
	public async Task Refresh_SavesOffersAndHistoryWithoutRecalculatingOurPrices()
	{
		await RefreshAsync(Extracted(Position("moscow", 100m, 6, 9), Position("voronezh", 120m, 8, null)));

		var offers = (await GetOffersAsync()).ToDictionary(x => x.SourceOfferKey);
		offers.Should().HaveCount(2);
		offers.Values.Should().OnlyContain(x => x.OfferForStorage == null);
		offers["moscow"].SourceWarehouseName.Should().Be("Warehouse moscow");
		offers["moscow"].DeliveryDays.Should().Be(6);
		offers["moscow"].GuaranteedDeliveryDays.Should().Be(9);
		offers["voronezh"].GuaranteedDeliveryDays.Should().BeNull();

		var stats = await Context.Set<PriceOfferDailyStat>().AsNoTracking().ToListAsync(CancellationToken);
		stats.Select(x => (x.ForStorage, x.PurchasePrice))
			.Should()
			.BeEquivalentTo([((string?)null, 100m), (null, 120m)]);
		(await Context.Set<DeliveryDailyStat>().AsNoTracking().CountAsync(CancellationToken)).Should().Be(0);
		Broker.PublishedMessagesOfType<ProductPriceOffersUpdatedEvent>().Should().BeEmpty();
	}

	[Fact]
	public async Task Refresh_NewData_ReplacesPreviousOffers()
	{
		await RefreshAsync(Extracted(Position("moscow", 100m, 6, 9), Position("voronezh", 120m, 8, 9)));

		await RefreshAsync(Extracted(Position("moscow", 90m, 5, 9)));

		var saved = (await GetOffersAsync()).Should().ContainSingle().Subject;
		saved.SourceOfferKey.Should().Be("moscow");
		saved.PurchasePrice.Should().Be(90m);
	}

	[Fact]
	public async Task Refresh_EmptyResponse_RemovesOnlyCompetitorOffers()
	{
		await AddSupplierOfferAsync();
		await RefreshAsync(Extracted(Position("moscow", 100m, 6, 9)));

		await RefreshAsync(OfferExtractionResult.ReturnedEmpty(Source));

		(await GetOffersAsync()).Should().ContainSingle().Which.OfferForStorage.Should().Be(StorageCode);
	}

	[Fact]
	public async Task Refresh_FailedRequest_KeepsPreviousOffers()
	{
		await RefreshAsync(Extracted(Position("moscow", 100m, 6, 9)));

		await RefreshAsync(OfferExtractionResult.RequestFailed(Source));

		(await GetOffersAsync()).Should().ContainSingle();
	}

	[Fact]
	public async Task Refresh_PublishesProductsOnlyForSuccessfulResponse()
	{
		await RefreshAsync(OfferExtractionResult.ReturnedEmpty(Source));
		Broker.PublishedMessagesOfType<MarketSourceProductsRequestedEvent>().Should().BeEmpty();

		await RefreshAsync(Extracted(Position("moscow", 100m, 6, 9)));

		var published = Broker.PublishedMessagesOfType<MarketSourceProductsRequestedEvent>()
			.Should()
			.ContainSingle()
			.Subject;
		published.Source.Should().Be(Source);
		published.RequestedStorageCode.Should().BeNull();
	}

	[Fact]
	public async Task ApplyProducts_WithoutStorage_SavesAnaloguesAsCompetitorOffersAndMarksThem()
	{
		var products = GetContext<ProductTestContext>().Products.Take(2).ToList();
		var producers = await Context.Set<Producer>()
			.AsNoTracking()
			.ToDictionaryAsync(x => x.Id, x => x.Name, CancellationToken);
		var analogue = CreateProduct(products[1], [Position("analogue", 80m, 3, null)], []);
		var root = CreateProduct(products[0], [Position("root", 100m, 6, 9)], [analogue]);

		await Mediator.Send(
			new ApplyMarketSourceProductsCommand(DateTime.UtcNow, Source, null, [root]),
			CancellationToken);

		var offers = await GetOffersAsync();
		offers.Should().OnlyContain(x => x.OfferForStorage == null && x.Source == Source);
		offers.Select(x => (x.ProductId, x.PurchasePrice))
			.Should()
			.BeEquivalentTo([(products[0].Id, 100m), (products[1].Id, 80m)]);
		var markers = Scope.ServiceProvider.GetRequiredService<IOfferRequestMarkerService>();
		(await markers.HasAnyMarkerAsync(Source, products[1].Id, null, CancellationToken)).Should().BeTrue();

		MarketSourceProduct CreateProduct(
			Product product,
			IReadOnlyList<MarketSourcePosition> positions,
			IReadOnlyList<MarketSourceProduct> analogues)
			=> new()
			{
				Id = string.Empty,
				Number = product.Sku.Value,
				Brand = producers[product.ProducerId],
				Names = [],
				Analogues = analogues,
				Positions = positions
			};
	}

	[Fact]
	public async Task GetOffers_ReturnsActualCompetitorOffersOrderedByPrice()
	{
		await AddSupplierOfferAsync();
		await RefreshAsync(Extracted(Position("expensive", 120m, 8, null), Position("cheap", 100m, 6, 9)));
		var otherCurrencyId = GetContext<CurrencyTestContext>().Currencies[1].Id;
		var converter = new Mock<ICurrencyConverter>();
		converter
			.Setup(x => x.ConvertAsync(
				It.IsAny<decimal>(),
				CurrencyId,
				otherCurrencyId,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync((decimal price, int _, int _, CancellationToken _) => price * 2);

		var result = await GetCompetitorOffersAsync(converter.Object, otherCurrencyId);

		var today = DateTime.UtcNow.Date;
		result.Offers
			.Select(x => (x.WarehouseName, x.PurchasePrice, x.CurrencyId, x.DeliveryDate, x.GuaranteedDeliveryDate))
			.Should()
			.Equal(
				("Warehouse cheap", 200m, otherCurrencyId, today.AddDays(6), today.AddDays(9)),
				("Warehouse expensive", 240m, otherCurrencyId, today.AddDays(8), null));
	}

	[Fact]
	public async Task GetOffers_FiltersBySource()
	{
		await AddCompetitorOfferAsync("First", 100m, CurrencyId);
		await AddCompetitorOfferAsync("Second", 90m, CurrencyId);

		var filtered = await GetCompetitorOffersAsync(sources: [new MarketSourceKey("First")]);
		var all = await GetCompetitorOffersAsync();

		filtered.Offers.Should().ContainSingle().Which.Source.Value.Should().Be("First");
		all.Offers.Should().HaveCount(2);
	}

	[Theory]
	[InlineData("purchasePrice")]
	[InlineData("availableQuantity")]
	[InlineData("deliveryDays")]
	[InlineData("guaranteedDeliveryDays")]
	[InlineData("deliveryProbability")]
	[InlineData("source")]
	[InlineData("updatedAt")]
	public async Task GetOffers_SupportsEverySortField(string field)
	{
		await AddCompetitorOfferAsync("First", 100m, CurrencyId);

		var result = await GetCompetitorOffersAsync(sortBy: [new SortExpression(field)]);

		result.Offers.Should().ContainSingle();
	}

	[Fact]
	public async Task GetOffers_SortsAndPaginates()
	{
		await AddCompetitorOfferAsync("First", 100m, CurrencyId);
		await AddCompetitorOfferAsync("Second", 50m, CurrencyId);
		await AddCompetitorOfferAsync("Third", 120m, CurrencyId);
		SortExpression[] sortBy = [new("purchasePrice", true)];

		var first = await GetCompetitorOffersAsync(pagination: new Pagination(0, 2), sortBy: sortBy);
		var second = await GetCompetitorOffersAsync(pagination: new Pagination(1, 2), sortBy: sortBy);

		first.Offers.Select(x => x.Source.Value).Should().Equal("Third", "First");
		second.Offers.Select(x => x.Source.Value).Should().Equal("Second");
	}

	private Task<GetCompetitorOffersResult> GetCompetitorOffersAsync(
		ICurrencyConverter? converter = null,
		int? currencyId = null,
		IReadOnlyCollection<MarketSourceKey>? sources = null,
		Pagination? pagination = null,
		IReadOnlyCollection<SortExpression>? sortBy = null)
		=> new GetCompetitorOffersHandler(
				Mock.Of<ISender>(),
				Scope.ServiceProvider.GetRequiredService<IReadRepository<PriceOffer, Guid>>(),
				converter ?? Mock.Of<ICurrencyConverter>())
			.Handle(
				new GetCompetitorOffersQuery(
					ProductId,
					currencyId ?? CurrencyId,
					sources ?? [],
					pagination,
					sortBy ?? []),
				CancellationToken);

	private async Task AddCompetitorOfferAsync(string source, decimal price, int currencyId)
	{
		await Context.AddAsync(
			PriceOffer.CreateForCompetitor(
				ProductId,
				currencyId,
				price,
				new MarketSourceKey(source),
				"offer",
				null,
				1,
				1,
				1,
				0,
				1,
				null,
				95,
				DateTime.UtcNow.AddDays(1)),
			CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
	}

	private async Task RefreshAsync(OfferExtractionResult extracted)
	{
		var extractor = new Mock<IOfferExtractorService>();
		extractor
			.Setup(x => x.ExtractOffers(
				MarketSourceRoles.Competitor,
				null,
				ProductId,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync([extracted]);

		await new RefreshOffersHandler(
				extractor.Object,
				Scope.ServiceProvider.GetRequiredService<IApplicationTransaction>(),
				Mock.Of<IJobService>(),
				new OffersRefreshJobProvider())
			.Handle(new RefreshOffersCommand(ProductId, null), CancellationToken);
	}

	private OfferExtractionResult Extracted(params MarketSourcePosition[] positions)
		=> OfferExtractionResult.Success(
			Source,
			new MarketSourceProduct
			{
				Id = "product",
				Number = "number",
				Brand = "brand",
				Names = [],
				Analogues = [],
				Positions = positions
			});

	private MarketSourcePosition Position(string id, decimal price, int minDays, int? maxDays)
		=> new()
		{
			Id = id,
			WarehouseName = $"Warehouse {id}",
			PurchaseInfo = new PurchaseInfo
			{
				AvailableQuantity = 8,
				MinimumPurchaseQuantity = 1,
				QuantityCoefficient = 1,
				DaysToRefund = 14,
				PriceInfo = new PriceInfo { Price = price, CurrencyCode = CurrencyCode }
			},
			DeliveryInfo = new DeliveryInfo
			{
				DeliveryDate = DateTime.UtcNow.AddDays(minDays),
				GuaranteedDeliveryDate = maxDays is { } days ? DateTime.UtcNow.AddDays(days) : null,
				DeliveryProbability = 95,
				OrderTill = null
			}
		};

	private Task<PriceOffer> AddSupplierOfferAsync()
		=> new PriceOfferDataBuilder(Faker)
			.WithProductId(ProductId)
			.WithCurrencyId(CurrencyId)
			.WithStorageCode(StorageCode)
			.BuildAndAddToDb(Context);

	private Task<List<PriceOffer>> GetOffersAsync()
		=> Context.Set<PriceOffer>().AsNoTracking().ToListAsync(CancellationToken);
}
