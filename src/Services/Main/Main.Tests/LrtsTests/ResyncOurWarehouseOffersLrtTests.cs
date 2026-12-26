using Application.Common;
using FluentAssertions;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Lrts.ResyncOurWarehouseOffers;
using Pricing.Entities.Offers;
using Pricing.Entities.Static;
using Tests.Extensions;
using Tests.PricingTests.DataBuilders.Offers;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.LrtsTests;

public sealed class ResyncOurWarehouseOffersLrtTests : LrtIntegrationTest<ResyncOurWarehouseOffersLrt, NoneInputState, ResyncOurWarehouseOffersState>
{
	public ResyncOurWarehouseOffersLrtTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	[Fact]
	public async Task Execute_RemovesEmptyOurWarehouseOffersAndKeepsSupplierOnes()
	{
		await AddOfferAsync(PriceOfferSources.OurWarehouse, 0);
		await AddOfferAsync(PriceOfferSources.OurWarehouse, -2);
		var supplierEmpty = await AddOfferAsync(ArmtekMarketSource.SourceKey, 0);

		var execution = await ExecuteLrt(new NoneInputState());

		execution.ShouldSucceed();
		var remaining = await Context.Set<PriceOffer>()
			.AsNoTracking()
			.Select(x => x.Id)
			.ToListAsync(CancellationToken);
		remaining.Should().BeEquivalentTo([supplierEmpty.Id]);
	}

	private Task<PriceOffer> AddOfferAsync(MarketSourceKey source, int quantity)
		=> new PriceOfferDataBuilder(Faker)
			.WithProductId(GetContext<ProductTestContext>().Products[0].Id)
			.WithStorageCode(GetContext<StorageTestContext>().Storages.First().Code)
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.WithSource(source)
			.WithAvailableQuantity(quantity)
			.BuildAndAddToDb(Context, CancellationToken);
}
