using System.Net;
using Integrations.Common;
using Integrations.MarketSource.Connections;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Models;
using Integrations.MarketSource.Models.Requests;
using Integrations.TruckDrive.Interfaces;
using Integrations.TruckDrive.Models;
using Integrations.TruckDrive.Parsing;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.Extensions.Logging;

namespace Integrations.TruckDrive;

public class TruckDriveMarketSourceClient(
	ITruckDriveClient client,
	IConnectionProvider<TruckDriveConnection> connectionProvider,
	TimeProvider timeProvider,
	ILogger<TruckDriveMarketSourceClient> logger) : IMarketSourceClient
{
	private const string Currency = "RUB";

	private const int DefaultDeliveryProbability = 95;

	public MarketSourceKey Source => TruckDriveMarketSource.SourceKey;

	public async Task<Response<IReadOnlyList<MarketSourceProduct>>> GetProductsAsync(
		GetProductsRequest request,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(request.Brand))
			return Response<IReadOnlyList<MarketSourceProduct>>.Fail(
				HttpStatusCode.UnprocessableEntity,
				"TruckDrive requires a brand");

		var response = await client.GetOffersAsync(
			request.Number,
			request.Brand,
			request.ShowAnalogues,
			cancellationToken);
		if (!response.Success)
			return Response<IReadOnlyList<MarketSourceProduct>>.FromFail(response);

		var page = response.ValueOrThrow;
		if (page.Status == TruckDrivePageStatus.NotFound)
			return Response<IReadOnlyList<MarketSourceProduct>>.Ok([]);

		if (page.Status != TruckDrivePageStatus.Found)
		{
			logger.LogWarning(
				"TruckDrive page was not read. Status: {Status}, Number: {Number}, Brand: {Brand}",
				page.Status,
				request.Number,
				request.Brand);
			return Response<IReadOnlyList<MarketSourceProduct>>.Fail(
				HttpStatusCode.UnprocessableEntity,
				$"TruckDrive page was not read: {page.Status}");
		}

		var storeIds = page.Offers
			.Concat(page.Analogues.SelectMany(x => x.Offers))
			.Select(x => x.StoreId)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
		var stores = await LoadStoresAsync(storeIds, cancellationToken);
		var today = timeProvider.GetUtcNow().UtcDateTime.Date;

		return Response<IReadOnlyList<MarketSourceProduct>>.Ok(
		[
			CreateProduct(
				request.Number,
				request.Brand,
				page.ProductName,
				page.Offers,
				page
					.Analogues
					.Select(x => CreateProduct(
						x.Number,
						x.Brand,
						x.ProductName,
						x.Offers,
						[]))
					.ToList())
		]);

		MarketSourceProduct CreateProduct(
			string number,
			string brand,
			string? name,
			IReadOnlyList<TruckDriveOffer> offers,
			IReadOnlyList<MarketSourceProduct> analogues)
			=> new()
			{
				Id = string.Empty,
				Number = number,
				Brand = brand,
				Names = name == null ? [] : [name],
				Analogues = analogues,
				Positions = offers
					.Select(x => CreatePosition(x, stores.GetValueOrDefault(x.StoreId), today))
					.ToList()
			};
	}

	public async Task<ConnectionCheck> CheckConnectionAsync(CancellationToken cancellationToken = default)
		=> await connectionProvider.CheckConnectionAsync(cancellationToken);

	private async Task<Dictionary<string, TruckDriveStoreDescription>> LoadStoresAsync(
		IReadOnlyCollection<string> storeIds,
		CancellationToken token)
	{
		try
		{
			var response = await client.GetStoreDescriptionsAsync(storeIds, token);
			if (response.Success)
				return response
					.ValueOrThrow
					.Where(x => !string.IsNullOrWhiteSpace(x.Id))
					.GroupBy(x => x.Id!, StringComparer.OrdinalIgnoreCase)
					.ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

			logger.LogWarning(
				"TruckDrive store descriptions were not loaded. Status: {StatusCode}, Error: {Error}",
				response.StatusCode,
				response.Error);
		}
		catch (Exception ex) when (!token.IsCancellationRequested)
		{
			logger.LogWarning(ex, "TruckDrive store descriptions were not loaded");
		}

		return [];
	}

	private static MarketSourcePosition CreatePosition(
		TruckDriveOffer offer,
		TruckDriveStoreDescription? store,
		DateTime today)
		=> new()
		{
			Id = offer.StoreId,
			WarehouseName = offer.StoreName,
			PurchaseInfo = new PurchaseInfo
			{
				AvailableQuantity = offer.Quantity,
				MinimumPurchaseQuantity = offer.QuantityCoefficient,
				QuantityCoefficient = offer.QuantityCoefficient,
				DaysToRefund = store is { HasReturn: not false, ReturnDaysCount: { } days } ? days : 0,
				PriceInfo = new PriceInfo
				{
					Price = offer.Price,
					CurrencyCode = Currency
				}
			},
			DeliveryInfo = offer.DeliveryDays is { } deliveryDays
				? new DeliveryInfo
				{
					DeliveryDate = today.AddDays(deliveryDays),
					GuaranteedDeliveryDate = GetMaximumDays(store) is { } maximum
						? today.AddDays(Math.Max(deliveryDays, maximum))
						: null,
					DeliveryProbability = store?.DeliveryProbability ?? DefaultDeliveryProbability,
					OrderTill = null
				}
				: null
		};

	private static int? GetMaximumDays(TruckDriveStoreDescription? store)
		=> store is null or { HideDeliveryDates: true }
			? null
			: TruckDriveDeliveryDaysParser.ParseMaximumDays(store.Description);
}
