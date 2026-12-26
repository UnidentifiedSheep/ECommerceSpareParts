using Integrations.Common;
using Integrations.Favorit.Models;
using Integrations.Favorit.Requests;
using Integrations.Favorit.Responses;
using Integrations.MarketSource.Connections;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Models;
using Integrations.MarketSource.Models.Requests;
using Integrations.MarketSource.Settings;
using MarketSources.Models;
using MarketSources.Sources;

namespace Integrations.Favorit;

public class FavoritPartsMarketSourceClient(
	IFavoritPartsClient client,
	IMarketSourceSettingsProvider<FavoriteSettings> settingsProvider,
	IConnectionProvider<FavoritConnection> connectionProvider) : IMarketSourceClient
{
	public MarketSourceKey Source => FavoritPartsMarketSource.SourceKey;

	public async Task<Response<IReadOnlyList<MarketSourceProduct>>> GetProductsAsync(
		GetProductsRequest request,
		CancellationToken cancellationToken = default)
	{
		var result = await client.GetPricesAsync(AdaptRequest(request), cancellationToken);

		if (!result.Success)
			return Response<IReadOnlyList<MarketSourceProduct>>.Fail(result.StatusCode, result.Error);

		var settings = await settingsProvider.GetSettingsAsync(cancellationToken);
		return Response<IReadOnlyList<MarketSourceProduct>>.Ok(AdaptResponse(result.ValueOrThrow, settings));
	}

	public async Task<ConnectionCheck> CheckConnectionAsync(CancellationToken cancellationToken = default)
		=> await connectionProvider.CheckConnectionAsync(cancellationToken);

	private static GetPricesRequest AdaptRequest(GetProductsRequest request)
		=> new()
		{
			Brand = request.Brand,
			Number = request.Number,
			ShowAnalogues = request.ShowAnalogues,
			ShowIsRefundable = true
		};

	private static List<MarketSourceProduct>
		AdaptResponse(GetPricesResponse response, FavoriteSettings settings)
		=> response.Goods.Select(good => AdaptGood(good, settings)).ToList();

	private static MarketSourceProduct AdaptGood(Good good, FavoriteSettings settings)
		=> new()
		{
			Brand = good.Brand,
			Id = good.Id,
			Names = [good.Name],
			Number = good.Number,
			Analogues = good.Analogues.Select(x => AdaptGood(x, settings)).ToList(),
			Positions = good
				.Warehouses
				.Select(x => new MarketSourcePosition
				{
					Id = x.Id,
					PurchaseInfo = new PurchaseInfo
					{
						AvailableQuantity = x.Stock,
						DaysToRefund = 0,
						PartnerWarehouse = !x.Own,
						QuantityCoefficient = good.Rate,
						MinimumPurchaseQuantity = 1,
						PriceInfo = new PriceInfo
						{
							CurrencyCode = "RUB", Price = x.Price
						}
					},
					DeliveryInfo = new DeliveryInfo
					{
						DeliveryDate = x.ShipmentDate.UtcDateTime.Date.AddDays(settings.MinDaysToDelivery),
						DeliveryProbability = 99,
						GuaranteedDeliveryDate = x.ShipmentDate.Date.AddDays(settings.MaxDaysToDelivery),
						OrderTill = DateTime.UtcNow.Date.Add(x.ShipmentDate.UtcDateTime.TimeOfDay)
					}
				})
				.ToList()
		};
}
