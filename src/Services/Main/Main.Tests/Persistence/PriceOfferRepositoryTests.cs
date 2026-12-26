using FluentAssertions;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Entities.Offers;
using Tests.PricingTests.DataBuilders.Offers;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.Persistence;

public sealed class PriceOfferRepositoryTests : IntegrationTest
{
	private const string WarehouseKey = "warehouse-1";

	public PriceOfferRepositoryTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	private IPriceOfferRepository Repository
		=> Scope.ServiceProvider.GetRequiredService<IPriceOfferRepository>();

	private int ProductId => GetContext<ProductTestContext>().Products[0].Id;

	private string StorageCode => GetContext<StorageTestContext>().Storages.First().Code;

	private int CurrencyId => GetContext<CurrencyTestContext>().Currencies[0].Id;

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Upsert_SameCompetitorOffer_UpdatesExistingRow(bool inTransaction)
	{
		await Repository.UpsertOffersAsync([CompetitorOffer(100m, "Old name")], CancellationToken);

		if (inTransaction)
		{
			await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
			await Repository.UpsertOffersAsync([CompetitorOffer(120m, "New name")], CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}
		else
			await Repository.UpsertOffersAsync([CompetitorOffer(120m, "New name")], CancellationToken);

		var saved = (await GetOffersAsync()).Should().ContainSingle().Subject;
		saved.OfferForStorage.Should().BeNull();
		saved.PurchasePrice.Should().Be(120m);
		saved.SourceWarehouseName.Should().Be("New name");
	}

	[Fact]
	public async Task Upsert_StorageAndCompetitorOffers_StoredAsSeparateRows()
	{
		var supplierOffer = new PriceOfferDataBuilder(Faker)
			.WithProductId(ProductId)
			.WithCurrencyId(CurrencyId)
			.WithStorageCode(StorageCode)
			.Build();

		await Repository.UpsertOffersAsync(
			[supplierOffer, CompetitorOffer(100m, null)],
			CancellationToken);

		(await GetOffersAsync())
			.Select(x => x.OfferForStorage)
			.Should()
			.BeEquivalentTo([StorageCode, null]);
	}

	private PriceOffer CompetitorOffer(decimal price, string? warehouseName)
		=> PriceOffer.CreateForCompetitor(
			ProductId,
			CurrencyId,
			price,
			ArmtekMarketSource.SourceKey,
			WarehouseKey,
			warehouseName,
			8,
			1,
			1,
			14,
			6,
			9,
			95,
			DateTime.UtcNow.AddDays(1));

	private Task<List<PriceOffer>> GetOffersAsync()
		=> Context.Set<PriceOffer>().AsNoTracking().ToListAsync(CancellationToken);
}
