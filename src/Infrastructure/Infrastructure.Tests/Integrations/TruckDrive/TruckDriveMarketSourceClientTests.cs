using System.Net;
using Integrations.Common;
using Integrations.MarketSource.Models;
using Integrations.MarketSource.Models.Requests;
using Integrations.TruckDrive;
using Integrations.TruckDrive.Interfaces;
using Integrations.TruckDrive.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Infrastructure.Tests.Integrations.TruckDrive;

public sealed class TruckDriveMarketSourceClientTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	private readonly StubClient _client = new();

	[Fact]
	public async Task GetProductsAsync_CombinesOfferWithStoreDescription()
	{
		_client.Stores =
		[
			Store() with { Id = "STORE-1" }
		];

		var position = await GetPositionAsync();

		Assert.Equal("store-1", position.Id);
		Assert.Equal("ЦС Москва", position.WarehouseName);
		Assert.Equal(4576, position.PurchaseInfo!.PriceInfo.Price);
		Assert.Equal("RUB", position.PurchaseInfo.PriceInfo.CurrencyCode);
		Assert.Equal(14, position.PurchaseInfo.DaysToRefund);
		Assert.Equal(95, position.DeliveryInfo!.DeliveryProbability);
		Assert.Equal(Now.UtcDateTime.Date.AddDays(2), position.DeliveryInfo.DeliveryDate);
		Assert.Equal(Now.UtcDateTime.Date.AddDays(9), position.DeliveryInfo.GuaranteedDeliveryDate);
	}

	[Fact]
	public async Task GetProductsAsync_WhenDescriptionsFail_KeepsPricesWithDefaults()
	{
		_client.Stores = null;

		var position = await GetPositionAsync();

		Assert.Equal(4576, position.PurchaseInfo!.PriceInfo.Price);
		Assert.Equal(0, position.PurchaseInfo.DaysToRefund);
		Assert.Equal(95, position.DeliveryInfo!.DeliveryProbability);
		Assert.Null(position.DeliveryInfo.GuaranteedDeliveryDate);
	}

	[Fact]
	public async Task GetProductsAsync_WithoutReturn_SetsZeroRefundDays()
	{
		_client.Stores = [Store() with { HasReturn = false }];

		Assert.Equal(0, (await GetPositionAsync()).PurchaseInfo!.DaysToRefund);
	}

	[Fact]
	public async Task GetProductsAsync_WithHiddenDates_LeavesMaximumUnknown()
	{
		_client.Stores = [Store() with { HideDeliveryDates = true }];

		Assert.Null((await GetPositionAsync()).DeliveryInfo!.GuaranteedDeliveryDate);
	}

	[Fact]
	public async Task GetProductsAsync_WhenMaximumIsLessThanMinimum_TakesMinimum()
	{
		_client.Stores = [Store() with { Description = "Срок поставки 1 день" }];

		var delivery = (await GetPositionAsync()).DeliveryInfo!;
		Assert.Equal(delivery.DeliveryDate, delivery.GuaranteedDeliveryDate);
	}

	[Fact]
	public async Task GetProductsAsync_ReturnsAnaloguesWithTheirOffers()
	{
		var offer = _client.Page.Offers[0];
		_client.Page = _client.Page with
		{
			Analogues =
			[
				new TruckDriveAnalogue
				{
					Number = "LX273",
					Brand = "MANN",
					ProductName = "Фильтр",
					Offers = [offer with { Price = 700 }, offer with { StoreId = "store-2", Price = 650 }]
				}
			]
		};

		var product = Assert.Single((await GetProductsAsync()).ValueOrThrow);

		Assert.Equal(["store-1", "store-2"], _client.RequestedStores);
		var analogue = Assert.Single(product.Analogues);
		Assert.Equal(("MANN", "LX273"), (analogue.Brand, analogue.Number));
		Assert.Equal(["Фильтр"], analogue.Names);
		Assert.Equal([700m, 650m], analogue.Positions.Select(x => x.PurchaseInfo!.PriceInfo.Price));
		Assert.Equal(14, analogue.Positions[0].PurchaseInfo!.DaysToRefund);
	}

	[Fact]
	public async Task GetProductsAsync_WhenNotFound_ReturnsEmptyList()
	{
		_client.Page = new TruckDriveOffersPage { Status = TruckDrivePageStatus.NotFound };

		var response = await GetProductsAsync();

		Assert.True(response.Success);
		Assert.Empty(response.ValueOrThrow);
	}

	[Theory]
	[InlineData(TruckDrivePageStatus.PricesHidden)]
	[InlineData(TruckDrivePageStatus.Unrecognized)]
	public async Task GetProductsAsync_WhenPageIsNotReadable_ReturnsFail(TruckDrivePageStatus status)
	{
		_client.Page = new TruckDriveOffersPage { Status = status };

		Assert.False((await GetProductsAsync()).Success);
	}

	private async Task<MarketSourcePosition> GetPositionAsync()
		=> Assert.Single(Assert.Single((await GetProductsAsync()).ValueOrThrow).Positions);

	private Task<Response<IReadOnlyList<MarketSourceProduct>>> GetProductsAsync()
		=> new TruckDriveMarketSourceClient(
			_client,
			new StubConnectionProvider(),
			new StubTimeProvider(),
			NullLogger<TruckDriveMarketSourceClient>.Instance).GetProductsAsync(
			new GetProductsRequest
			{
				Number = "A152", Brand = "M-FILTER"
			},
			CancellationToken);

	private static TruckDriveStoreDescription Store()
		=> new()
		{
			Id = "store-1",
			Description = "В Москве 6 дней, в Санкт-Петербурге 9 дней",
			DeliveryProbability = 95,
			HasReturn = true,
			ReturnDaysCount = 14
		};

	private sealed class StubTimeProvider : TimeProvider
	{
		public override DateTimeOffset GetUtcNow() => Now;
	}

	private sealed class StubClient : ITruckDriveClient
	{
		public TruckDriveOffersPage Page { get; set; } = new()
		{
			Status = TruckDrivePageStatus.Found,
			Offers =
			[
				new TruckDriveOffer
				{
					StoreId = "store-1",
					StoreName = "ЦС Москва",
					Price = 4576,
					Quantity = 7,
					QuantityCoefficient = 1,
					DeliveryDays = 2
				}
			]
		};

		public IReadOnlyCollection<string> RequestedStores { get; private set; } = [];

		public IReadOnlyList<TruckDriveStoreDescription>? Stores { get; set; } = [Store()];

		public Task<Response<TruckDriveOffersPage>> GetOffersAsync(
			string number,
			string brand,
			bool withAnalogues,
			CancellationToken token = default)
			=> Task.FromResult(Response<TruckDriveOffersPage>.Ok(Page));

		public Task<Response<IReadOnlyList<TruckDriveStoreDescription>>> GetStoreDescriptionsAsync(
			IReadOnlyCollection<string> storeIds,
			CancellationToken token = default)
		{
			RequestedStores = storeIds;
			return Task.FromResult(
				Stores == null
					? Response<IReadOnlyList<TruckDriveStoreDescription>>.Fail(HttpStatusCode.BadGateway)
					: Response<IReadOnlyList<TruckDriveStoreDescription>>.Ok(Stores));
		}
	}
}
