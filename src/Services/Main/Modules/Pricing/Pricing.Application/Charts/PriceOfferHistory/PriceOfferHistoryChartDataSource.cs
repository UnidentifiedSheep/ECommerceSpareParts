using System.Globalization;
using Application.Common.Interfaces.Repositories;
using Domain.Validation;
using Enums.Time;
using Extensions;
using Locan.Core.Interfaces;
using Main.Modules.Analytics.Abstractions.Charts;
using Main.Modules.Currency.Abstractions.Interfaces;
using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using Microsoft.EntityFrameworkCore;
using NamedObject.Core.Interfaces;
using Pricing.Entities;
using Pricing.Entities.Offers;
using SchemaGeneration.Abstractions;

namespace Pricing.Application.Charts.PriceOfferHistory;

public sealed class PriceOfferHistoryChartDataSource(
	IReadRepository<PriceOfferDailyStat, long> repository,
	ICurrencyRatesProvider ratesProvider,
	ICurrencyConverter converter,
	INamedObjectRegistry<IMarketSource> marketSources,
	ISchemaGenerator schemaGenerator)
	: ChartDataSourceNamedObject<PriceOfferHistoryDataPoint, PriceOfferHistoryChartQuery>(schemaGenerator)
{
	public const string DataSourceSystemName = nameof(PriceOfferHistoryChartDataSource);

	public override string SystemName => DataSourceSystemName;

	public override ILocalizableMessage NameLocalizationMessage => PriceOfferHistoryChartNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> PriceOfferHistoryChartDescriptionMessage.Instance;

	public override async Task<ChartDataResult<PriceOfferHistoryDataPoint>> QueryAsync(
		PriceOfferHistoryChartQuery queryInput,
		CancellationToken cancellationToken)
	{
		queryInput.EnsureNotNull(PriceOfferHistoryQueryRequiredMessage.Instance).Validate();

		var stats = Filter(queryInput);
		var periods = await GetPeriodStartsAsync(stats, queryInput, cancellationToken);
		if (periods.Count == 0)
			return new ChartDataResult<PriceOfferHistoryDataPoint>([], null);

		var page = periods.Take(queryInput.Size).ToArray();
		var fromDay = page.Min();
		var toDay = page.Max().ToPeriodEnd(queryInput.Granularity);
		var pageStats = await stats
			.Where(x => x.Day >= fromDay && x.Day <= toDay)
			.ToListAsync(cancellationToken);

		var prices = new List<ConvertedStat>(pageStats.Count);
		foreach (var stat in pageStats)
			prices.Add(new ConvertedStat(
				stat.Day.ToPeriodStart(queryInput.Granularity),
				stat.Source,
				await ConvertAsync(stat, queryInput.CurrencyId, cancellationToken),
				stat.OffersCount));

		var sourcesByPeriod = prices
			.GroupBy(price => price.PeriodStart)
			.ToDictionary(group => group.Key, ToSources);
		var points = page
			.Where(sourcesByPeriod.ContainsKey)
			.Select(period => new PriceOfferHistoryDataPoint
			{
				PeriodStart = ToUtc(period),
				Sources = sourcesByPeriod[period]
			})
			.ToArray();
		var nextCursor = periods.Count > queryInput.Size
			? ToUtc(page[^1]).ToString("O", CultureInfo.InvariantCulture)
			: null;

		return new ChartDataResult<PriceOfferHistoryDataPoint>(points, nextCursor);
	}

	private IQueryable<PriceOfferDailyStat> Filter(PriceOfferHistoryChartQuery queryInput)
	{
		var query = repository.Query.Where(x => x.ProductId == queryInput.ProductId);

		if (queryInput.Source is { } source)
			query = query.Where(x => x.Source == source);
		if (queryInput.Roles != MarketSourceRoles.None)
		{
			var sources = marketSources.All
				.Where(x => x.HasAnyRole(queryInput.Roles))
				.Select(x => x.Key)
				.ToList();
			query = query.Where(x => sources.Contains(x.Source));
		}

		if (queryInput.StorageCode is { } storageCode)
			query = query.Where(x => x.ForStorage == storageCode || x.ForStorage == null);
		if (queryInput.StartDate is { } startDate)
		{
			var startDay = DateOnly.FromDateTime(startDate);
			query = query.Where(x => x.Day >= startDay);
		}

		if (queryInput.EndDate is { } endDate)
		{
			var endDay = DateOnly.FromDateTime(endDate);
			query = query.Where(x => x.Day <= endDay);
		}

		return query;
	}

	private static async Task<IReadOnlyList<DateOnly>> GetPeriodStartsAsync(
		IQueryable<PriceOfferDailyStat> stats,
		PriceOfferHistoryChartQuery queryInput,
		CancellationToken cancellationToken)
	{
		var granularity = queryInput.Granularity;
		var periods = stats
			.Select(x => new DateOnly(
				x.Day.Year,
				granularity == TimeGranularity.Year ? 1 : x.Day.Month,
				granularity == TimeGranularity.Day ? x.Day.Day : 1))
			.Distinct();

		if (queryInput.Cursor is { } cursor)
		{
			var cursorDay = DateOnly.FromDateTime(cursor);
			periods = queryInput.Descending
				? periods.Where(x => x < cursorDay)
				: periods.Where(x => x > cursorDay);
		}

		return await (queryInput.Descending ? periods.OrderByDescending(x => x) : periods.OrderBy(x => x))
			.Take(queryInput.Size + 1)
			.ToListAsync(cancellationToken);
	}

	private async Task<decimal> ConvertAsync(
		PriceOfferDailyStat stat,
		int? currencyId,
		CancellationToken cancellationToken)
	{
		if (currencyId == stat.CurrencyId)
			return stat.PurchasePrice;

		var seenAt = DateTime.SpecifyKind(stat.LastSeenAt, DateTimeKind.Utc);
		var fromRate = await ratesProvider.GetRate(stat.CurrencyId, seenAt, cancellationToken);
		if (currencyId is not { } targetCurrencyId)
			return converter.ToBase(stat.PurchasePrice, fromRate);

		var toRate = await ratesProvider.GetRate(targetCurrencyId, seenAt, cancellationToken);
		return converter.Convert(stat.PurchasePrice, fromRate, toRate);
	}

	private static IReadOnlyList<PriceOfferHistoryDataPointSource> ToSources(IEnumerable<ConvertedStat> prices)
		=> prices
			.GroupBy(price => price.Source)
			.OrderBy(group => group.Key.Value, StringComparer.Ordinal)
			.Select(group =>
			{
				var offersCount = group.Sum(price => price.OffersCount);
				return new PriceOfferHistoryDataPointSource
				{
					Source = group.Key,
					MinPrice = group.Min(price => price.Price),
					MaxPrice = group.Max(price => price.Price),
					AvgPrice = group.Sum(price => price.Price * price.OffersCount) / offersCount,
					OffersCount = offersCount
				};
			})
			.ToArray();

	private static DateTime ToUtc(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

	private sealed record ConvertedStat(DateOnly PeriodStart, MarketSourceKey Source, decimal Price, int OffersCount);
}
