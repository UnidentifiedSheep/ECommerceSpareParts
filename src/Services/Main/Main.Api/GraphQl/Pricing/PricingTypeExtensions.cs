using Enums;
using GraphQL.Common.Attributes;
using GraphQL.Common.Extensions;
using HotChocolate;
using HotChocolate.Types;
using Locan.Core.Interfaces.Localizers;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.MarketSources.Types;
using Main.Api.GraphQl.Pricing.DataLoaders;
using Main.Api.GraphQl.Pricing.Types;
using Main.Api.GraphQl.Pricing.Types.Inputs;
using Main.Api.GraphQl.Types;
using Main.Api.GraphQl.Types.Product;
using Main.Entities.Currency;
using Main.Modules.Analytics.Abstractions.Charts;
using Main.Modules.MarketSources.Application.Extensions;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MediatR;
using NamedObject.Core.Interfaces;
using Pricing.Application.Charts.PriceOfferHistory;
using Pricing.Application.Queries.Pricing;
using Pricing.Application.Queries.Pricing.GetRecommendedPrice;

namespace Main.Api.GraphQl.Pricing;

[ExtendObjectType<GqlProduct>]
public sealed class GqlProductPricingExtensions
{
	[GraphQLName("offers")]
	[RequireAllPermissions(PermissionCodes.PRICES_GET_DETAILED)]
	public async Task<IReadOnlyList<GqlPriceOption>> GetOffersAsync(
		[Parent] GqlProduct product,
		GqlProductOffersInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetPriceOptionsForProductQuery(
				product.Id,
				input.CurrencyId,
				input.StorageCode,
				input.Sources,
				input.Pagination,
				input.SortBy.ToSortExpressions()),
			cancellationToken);

		return result.PriceOptions.Select(option => new GqlPriceOption(option)).ToArray();
	}

	[GraphQLName("competitorOffers")]
	[RequireAllPermissions(PermissionCodes.PRICES_GET_DETAILED)]
	public async Task<IReadOnlyList<GqlPriceOffer>> GetCompetitorOffersAsync(
		[Parent] GqlProduct product,
		GqlProductCompetitorOffersInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetCompetitorOffersQuery(
				product.Id,
				input.CurrencyId,
				input.Sources,
				input.Pagination,
				input.SortBy.ToSortExpressions()),
			cancellationToken);

		return result.Offers.Select(offer => new GqlPriceOffer(offer)).ToArray();
	}

	[GraphQLName("priceOfferHistory")]
	[RequireAllPermissions(PermissionCodes.PRICES_GET_DETAILED)]
	public async Task<GqlPriceOfferHistory> GetPriceOfferHistoryAsync(
		[Parent] GqlProduct product,
		GqlPriceOfferHistoryInput input,
		INamedObjectRegistry<ChartDataSourceNamedObject> chartDataSources,
		CancellationToken cancellationToken)
	{
		var dataSource = (PriceOfferHistoryChartDataSource)chartDataSources.GetBySystemName(
			PriceOfferHistoryChartDataSource.DataSourceSystemName);
		var result = await dataSource.QueryAsync(
			new PriceOfferHistoryChartQuery
			{
				ProductId = product.Id,
				Granularity = input.Granularity,
				Cursor = input.Cursor.Value,
				Size = input.Cursor.Size,
				Descending = input.Descending,
				StartDate = input.StartDate,
				EndDate = input.EndDate,
				CurrencyId = input.CurrencyId,
				Source = input.Source,
				Roles = (input.Roles ?? []).Combine(),
				StorageCode = input.StorageCode
			},
			cancellationToken);
		return new GqlPriceOfferHistory(result);
	}

	[GraphQLName("recommendedPrice")]
	[RequireAnyPermission(PermissionCodes.PRICES_GET_STANDARD, PermissionCodes.PRICES_GET_DETAILED)]
	public async Task<GqlPriceRecommendation> GetRecommendedPriceAsync(
		[Parent] GqlProduct product,
		GqlRecommendedPriceInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetRecommendedPriceQuery(
				product.Id,
				input.CurrencyId,
				input.StorageCode,
				input.Quantity,
				input.Sources),
			cancellationToken);
		return new GqlPriceRecommendation(result.Item);
	}
}

[ExtendObjectType<GqlPriceOffer>]
public sealed class GqlPriceOfferExtensions
{
	[GraphQLName("product")]
	public GqlProduct GetProduct([Parent] GqlPriceOffer offer) => new(offer.ProductId);

	[GraphQLName("source")]
	public GqlMarketSource GetSource(
		[Parent] GqlPriceOffer offer,
		INamedObjectRegistry<IMarketSource> marketSources,
		IContextualLocalizer localizer)
		=> new(marketSources.GetBySystemName(offer.SourceKey).ToDto(localizer));

	[GraphQLName("currency")]
	public Task<GqlCurrency> GetCurrencyAsync(
		[Parent] GqlPriceOffer offer,
		ICurrencyByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> PricingCurrency.LoadAsync(
			offer.CurrencyId,
			loader,
			cancellationToken);
}

[ExtendObjectType<GqlPriceOption>]
public sealed class GqlPriceOptionExtensions
{
	[GraphQLName("currency")]
	public Task<GqlCurrency> GetCurrencyAsync(
		[Parent] GqlPriceOption option,
		ICurrencyByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> PricingCurrency.LoadAsync(
			option.CurrencyId,
			loader,
			cancellationToken);
}

[ExtendObjectType<GqlPriceRecommendation>]
public sealed class GqlPriceRecommendationExtensions
{
	[GraphQLName("currency")]
	public Task<GqlCurrency> GetCurrencyAsync(
		[Parent] GqlPriceRecommendation recommendation,
		ICurrencyByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> PricingCurrency.LoadAsync(
			recommendation.CurrencyId,
			loader,
			cancellationToken);
}

[ExtendObjectType<GqlMarkupGroup>]
public sealed class GqlMarkupGroupExtensions
{
	[GraphQLName("currency")]
	public async Task<GqlCurrency> GetCurrencyAsync(
		[Parent] GqlMarkupGroup group,
		IMarkupGroupByIdDataLoader groupLoader,
		ICurrencyByIdDataLoader currencyLoader,
		CancellationToken cancellationToken)
		=> await PricingCurrency.LoadAsync(
			await group.GetCurrencyIdAsync(groupLoader, cancellationToken),
			currencyLoader,
			cancellationToken);
}

internal static class PricingCurrency
{
	public static async Task<GqlCurrency> LoadAsync(
		int currencyId,
		ICurrencyByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> new(
			await loader.LoadAsync(currencyId, cancellationToken)
			?? throw new CurrencyNotFoundException(currencyId));
}
