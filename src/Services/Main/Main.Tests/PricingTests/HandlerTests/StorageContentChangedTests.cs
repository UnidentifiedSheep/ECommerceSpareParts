using Enums;
using FluentAssertions;
using Main.Entities.Storage.Storage;
using Main.Modules.Storage.Application.Commands.StorageContents.AddContent;
using Main.Modules.Storage.Application.Commands.StorageContents.SetToZeroContent;
using Main.Modules.Storage.Application.Dtos.Storage;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Pricing.Entities.Offers;
using Tests.DataBuilders.Storage;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.PricingTests.HandlerTests;

public sealed class StorageContentChangedTests : IntegrationTest
{
	public StorageContentChangedTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyRatesTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	[Fact]
	public async Task AddingStorageContent_CreatesOurWarehouseOffers()
	{
		var storage = GetContext<StorageTestContext>().Storages.First();
		var contents = NewContents(storage.Code, 3);

		await Mediator.Send(
			new AddContentCommand(
				contents,
				storage.Code,
				StorageMovementType.StorageContentAddition),
			CancellationToken);

		var storageContents = await Context.Set<StorageContent>()
			.AsNoTracking()
			.Where(x => x.StorageCode == storage.Code)
			.ToListAsync(CancellationToken);
		var offers = await Context.Set<PriceOffer>()
			.AsNoTracking()
			.Where(x => x.Source == OurWarehouseMarketSource.SourceKey && x.OfferForStorage == storage.Code)
			.ToListAsync(CancellationToken);

		storageContents.Should().NotBeEmpty();
		offers.Select(x => x.SourceOfferKey)
			.Should()
			.BeEquivalentTo(storageContents.Select(x => x.Id.ToString()));
		foreach (var content in storageContents)
		{
			var offer = offers.Single(x => x.SourceOfferKey == content.Id.ToString());
			offer.ProductId.Should().Be(content.ProductId);
			offer.AvailableQuantity.Should().Be(content.Count);
			offer.PurchasePrice.Should().Be(content.BuyPrice);
			offer.CurrencyId.Should().Be(content.CurrencyId);
		}
	}

	[Fact]
	public async Task SettingStorageContentToZero_RemovesOurWarehouseOffer()
	{
		var storage = GetContext<StorageTestContext>().Storages.First();

		await Mediator.Send(
			new AddContentCommand(
				NewContents(storage.Code, 2),
				storage.Code,
				StorageMovementType.StorageContentAddition),
			CancellationToken);

		var storageContents = await Context.Set<StorageContent>()
			.AsNoTracking()
			.Where(x => x.StorageCode == storage.Code)
			.OrderBy(x => x.Id)
			.ToListAsync(CancellationToken);
		var emptied = storageContents[0];

		await Mediator.Send(new SetToZeroContentCommand(emptied.Id, emptied.RowVersion), CancellationToken);

		var offerKeys = await Context.Set<PriceOffer>()
			.AsNoTracking()
			.Where(x => x.Source == OurWarehouseMarketSource.SourceKey && x.OfferForStorage == storage.Code)
			.Select(x => x.SourceOfferKey)
			.ToListAsync(CancellationToken);
		offerKeys.Should().BeEquivalentTo(storageContents.Skip(1).Select(x => x.Id.ToString()));
	}

	private List<NewStorageContentDto> NewContents(string storageCode, int count)
		=> new StorageContentBuilder(Faker)
			.WithProducts(GetContext<ProductTestContext>().Products)
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.WithPurchaseDate(DateTime.UtcNow)
			.WithStorageCode(storageCode)
			.BuildMany(count)
			.Select(x => new NewStorageContentDto
			{
				BuyPrice = x.BuyPrice,
				Count = x.Count,
				CurrencyId = x.CurrencyId,
				ProductId = x.ProductId,
				PurchaseDate = x.PurchaseDatetime
			})
			.ToList();
}
