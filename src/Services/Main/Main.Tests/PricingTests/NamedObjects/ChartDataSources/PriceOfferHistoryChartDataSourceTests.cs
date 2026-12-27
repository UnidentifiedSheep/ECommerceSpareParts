using System.Globalization;
using Application.Common.Interfaces.Repositories;
using Enums.Time;
using Exceptions;
using FluentAssertions;
using Main.Modules.Currency.Abstractions.Interfaces;
using Main.Modules.Currency.Application.Services;
using MarketSources.Enums;
using MarketSources.Models;
using MarketSources.Sources;
using MockQueryable;
using Moq;
using Pricing.Application.Charts.PriceOfferHistory;
using Pricing.Entities.Offers;
using SchemaGeneration.Abstractions;
using Tests.Stubs;

namespace Tests.PricingTests.NamedObjects.ChartDataSources;

public sealed class PriceOfferHistoryChartDataSourceTests
{
	private const int ProductId = 7;
	private const int OtherProductId = 8;
	private const int Usd = 2;
	private const int Eur = 3;

	private readonly List<PriceOfferDailyStat> _stats = [];
	private readonly Mock<ICurrencyRatesProvider> _rates = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task QueryAsync_WithoutStats_ReturnsEmptyResult()
	{
		var result = await DataSource().QueryAsync(Query(), Token);

		result.DataPoints.Should().BeEmpty();
		result.NextCursor.Should().BeNull();
	}

	[Fact]
	public async Task QueryAsync_AggregatesPricesPerPeriodAndSource()
	{
		Add(Stat(TmtrMarketSource.SourceKey, 120m, 1, At(2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 3, At(2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 140m, 1, At(2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 90m, 2, At(1)));
		Add(Stat(ArmtekMarketSource.SourceKey, 1m, 1, At(2), productId: OtherProductId));

		var result = await DataSource().QueryAsync(Query(currencyId: Usd), Token);

		result.DataPoints.Select(x => x.PeriodStart).Should().Equal(Day(2), Day(1));
		result.DataPoints[0].Sources.Should().BeEquivalentTo(
			[Source(ArmtekMarketSource.SourceKey, 100m, 140m, 110m, 4), Source(TmtrMarketSource.SourceKey, 120m, 120m, 120m, 1)],
			options => options.WithStrictOrdering());
		result.DataPoints[1].Sources.Should().BeEquivalentTo([Source(ArmtekMarketSource.SourceKey, 90m, 90m, 90m, 2)]);
		_rates.VerifyNoOtherCalls();
	}

	[Fact]
	public async Task QueryAsync_WithoutCurrency_ConvertsToBaseAtRateOfOfferDate()
	{
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 1, At(2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 1, At(1)));
		SetupRate(Usd, At(2), 0.04m);
		SetupRate(Usd, At(1), 0.02m);

		var result = await DataSource().QueryAsync(Query(), Token);

		result.DataPoints.Select(x => x.Sources.Single().AvgPrice).Should().Equal(2500m, 5000m);
	}

	[Fact]
	public async Task QueryAsync_WithCurrency_ConvertsToRequestedCurrencyAtRateOfOfferDate()
	{
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 1, At(1)));
		SetupRate(Usd, At(1), 2m);
		SetupRate(Eur, At(1), 3m);

		var result = await DataSource().QueryAsync(Query(currencyId: Eur), Token);

		result.DataPoints.Single().Sources.Single().MinPrice.Should().Be(150m);
	}

	[Theory]
	[InlineData(true, new[] { 3, 2 }, 2, new[] { 1 })]
	[InlineData(false, new[] { 1, 2 }, 2, new[] { 3 })]
	public async Task QueryAsync_PagesByCursorInRequestedDirection(
		bool descending,
		int[] firstPage,
		int cursorDay,
		int[] secondPage)
	{
		Add(Stat(ArmtekMarketSource.SourceKey, 10m, 1, At(1)));
		Add(Stat(ArmtekMarketSource.SourceKey, 10m, 1, At(2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 10m, 1, At(3)));

		var first = await DataSource().QueryAsync(Query(currencyId: Usd, size: 2, descending: descending), Token);
		var cursor = DateTime.Parse(first.NextCursor!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
		var second = await DataSource().QueryAsync(
			Query(currencyId: Usd, size: 2, descending: descending, cursor: cursor),
			Token);

		first.DataPoints.Select(x => x.PeriodStart).Should().Equal(firstPage.Select(Day));
		cursor.Should().Be(Day(cursorDay));
		second.DataPoints.Select(x => x.PeriodStart).Should().Equal(secondPage.Select(Day));
		second.NextCursor.Should().BeNull();
	}

	[Fact]
	public async Task QueryAsync_GroupsMonthsAndAppliesFilters()
	{
		Add(Stat(ArmtekMarketSource.SourceKey, 10m, 1, Utc(2026, 10, 3)));
		Add(Stat(ArmtekMarketSource.SourceKey, 30m, 1, Utc(2026, 10, 30)));
		Add(Stat(ArmtekMarketSource.SourceKey, 20m, 1, Utc(2026, 11, 2)));
		Add(Stat(ArmtekMarketSource.SourceKey, 99m, 1, Utc(2026, 11, 25)));
		Add(Stat(TmtrMarketSource.SourceKey, 5m, 1, Utc(2026, 10, 4)));
		Add(Stat(ArmtekMarketSource.SourceKey, 1m, 1, Utc(2026, 10, 5), storage: "other"));

		var result = await DataSource().QueryAsync(
			Query(
				currencyId: Usd,
				granularity: TimeGranularity.Month,
				descending: false,
				endDate: Utc(2026, 11, 20),
				source: ArmtekMarketSource.SourceKey,
				storageCode: "main"),
			Token);

		result.DataPoints.Select(x => (x.PeriodStart, x.Sources.Single().MinPrice, x.Sources.Single().MaxPrice))
			.Should()
			.Equal((Utc(2026, 10, 1), 10m, 30m), (Utc(2026, 11, 1), 20m, 20m));
	}

	[Theory]
	[InlineData(DateTimeKind.Unspecified, DateTimeKind.Utc, 10)]
	[InlineData(DateTimeKind.Utc, DateTimeKind.Local, 10)]
	[InlineData(DateTimeKind.Utc, DateTimeKind.Utc, 0)]
	[InlineData(DateTimeKind.Utc, DateTimeKind.Utc, 101)]
	public async Task QueryAsync_WithInvalidQuery_Throws(DateTimeKind startKind, DateTimeKind endKind, int size)
		=> await FluentActions.Awaiting(() => DataSource().QueryAsync(
				Query(
					size: size,
					startDate: DateTime.SpecifyKind(At(1), startKind),
					endDate: DateTime.SpecifyKind(At(2), endKind)),
				Token))
			.Should()
			.ThrowAsync<InvalidInputException>();

	[Fact]
	public async Task QueryAsync_WithStorage_IncludesOffersWithoutStorage()
	{
		var competitor = new MarketSourceKey("Competitor");
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 1, At(1)));
		Add(Stat(TmtrMarketSource.SourceKey, 90m, 1, At(1), storage: "other"));
		Add(Stat(competitor, 120m, 1, At(1), storage: null));

		var result = await DataSource().QueryAsync(Query(currencyId: Usd, storageCode: "main"), Token);

		result.DataPoints.Should().ContainSingle()
			.Which.Sources.Select(x => x.Source)
			.Should()
			.BeEquivalentTo([ArmtekMarketSource.SourceKey, competitor]);
	}

	[Fact]
	public async Task QueryAsync_WithRoles_ReturnsOnlySourcesWithAnyOfThem()
	{
		Add(Stat(ArmtekMarketSource.SourceKey, 100m, 1, At(1)));
		Add(Stat(TmtrMarketSource.SourceKey, 90m, 1, At(1), storage: "other"));
		Add(Stat(OurWarehouseMarketSource.SourceKey, 80m, 1, At(1)));
		Add(Stat(new MarketSourceKey("Competitor"), 120m, 1, At(1), storage: null));

		var suppliers = await SourcesAsync("main", MarketSourceRoles.Supplier);
		var suppliersAndOwn = await SourcesAsync(null, MarketSourceRoles.Supplier | MarketSourceRoles.Own);

		suppliers.Should().BeEquivalentTo([ArmtekMarketSource.SourceKey]);
		suppliersAndOwn.Should().BeEquivalentTo(
			[ArmtekMarketSource.SourceKey, TmtrMarketSource.SourceKey, OurWarehouseMarketSource.SourceKey]);
	}

	[Fact]
	public async Task QueryAsync_WithStartAfterEnd_Throws()
		=> await FluentActions.Awaiting(() => DataSource().QueryAsync(Query(startDate: At(2), endDate: At(1)), Token))
			.Should()
			.ThrowAsync<InvalidInputException>();

	private PriceOfferHistoryChartDataSource DataSource()
	{
		var repository = new Mock<IReadRepository<PriceOfferDailyStat, long>>();
		repository.Setup(x => x.Query).Returns(_stats.BuildMock());
		return new PriceOfferHistoryChartDataSource(
			repository.Object,
			_rates.Object,
			new CurrencyConverter(_rates.Object),
			MarketSourceRegistryStub.Create(),
			Mock.Of<ISchemaGenerator>());
	}

	private async Task<IEnumerable<MarketSourceKey>> SourcesAsync(
		string? storageCode,
		MarketSourceRoles roles)
	{
		var result = await DataSource().QueryAsync(
			Query(currencyId: Usd, storageCode: storageCode, roles: roles),
			Token);

		return result.DataPoints.SelectMany(x => x.Sources).Select(x => x.Source);
	}

	private void Add(PriceOfferDailyStat stat) => _stats.Add(stat);

	private void SetupRate(int currencyId, DateTime at, decimal rate)
		=> _rates.Setup(x => x.GetRate(currencyId, at, It.IsAny<CancellationToken>())).ReturnsAsync(rate);

	private static PriceOfferHistoryChartQuery Query(
		int? currencyId = null,
		DateTime? cursor = null,
		int size = 10,
		bool descending = true,
		TimeGranularity granularity = TimeGranularity.Day,
		DateTime? startDate = null,
		DateTime? endDate = null,
		MarketSourceKey? source = null,
		string? storageCode = null,
		MarketSourceRoles roles = MarketSourceRoles.None)
		=> new()
		{
			ProductId = ProductId,
			Granularity = granularity,
			Cursor = cursor,
			Size = size,
			Descending = descending,
			StartDate = startDate,
			EndDate = endDate,
			CurrencyId = currencyId,
			Source = source,
			Roles = roles,
			StorageCode = storageCode
		};

	private static PriceOfferDailyStat Stat(
		MarketSourceKey source,
		decimal price,
		int offersCount,
		DateTime seenAt,
		string? storage = "main",
		int productId = ProductId)
		=> PriceOfferDailyStat.Create(productId, source, storage, Usd, price, offersCount, seenAt);

	private static PriceOfferHistoryDataPointSource Source(
		MarketSourceKey source,
		decimal min,
		decimal max,
		decimal avg,
		int offersCount)
		=> new() { Source = source, MinPrice = min, MaxPrice = max, AvgPrice = avg, OffersCount = offersCount };

	private static DateTime At(int day) => new(2026, 12, day, 12, 0, 0, DateTimeKind.Utc);

	private static DateTime Day(int day) => Utc(2026, 12, day);

	private static DateTime Utc(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
}
