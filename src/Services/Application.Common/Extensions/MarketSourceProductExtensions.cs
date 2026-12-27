using Contracts.Models.MarketSource;
using Integrations.MarketSource.Models;

namespace Application.Common.Extensions;

public static class MarketSourceProductExtensions
{
	public static ContractMarketSourceProductDto ToContract(this MarketSourceProduct product)
		=> new()
		{
			Id = product.Id,
			Names = product.Names,
			Number = product.Number,
			Brand = product.Brand,
			Analogues = product.Analogues.Select(z => z.ToContract()).ToList(),
			Positions = product
				.Positions
				.Select(z => new ContractMarketSourcePositionDto
				{
					Id = z.Id,
					WarehouseName = z.WarehouseName,
					DeliveryInfo = z.DeliveryInfo == null
						? null
						: new ContractDeliveryInfoDto
						{
							DeliveryDate = z.DeliveryInfo.DeliveryDate,
							DeliveryProbability = z.DeliveryInfo.DeliveryProbability,
							GuaranteedDeliveryDate = z.DeliveryInfo.GuaranteedDeliveryDate,
							OrderTill = z.DeliveryInfo.OrderTill
						},
					PurchaseInfo = z.PurchaseInfo == null
						? null
						: new ContractPurchaseInfoDto
						{
							AvailableQuantity = z.PurchaseInfo.AvailableQuantity,
							DaysToRefund = z.PurchaseInfo.DaysToRefund,
							MinimumPurchaseQuantity = z.PurchaseInfo.MinimumPurchaseQuantity,
							PartnerWarehouse = z.PurchaseInfo.PartnerWarehouse,
							PriceInfo = new ContractPriceInfoDto
							{
								CurrencyCode = z.PurchaseInfo.PriceInfo.CurrencyCode,
								Price = z.PurchaseInfo.PriceInfo.Price
							},
							QuantityCoefficient = z.PurchaseInfo.QuantityCoefficient
						}
				})
				.ToList()
		};

	public static MarketSourceProduct FromContract(this ContractMarketSourceProductDto product)
		=> new()
		{
			Id = product.Id,
			Names = product.Names,
			Number = product.Number,
			Brand = product.Brand,
			Analogues = product.Analogues.Select(z => z.FromContract()).ToList(),
			Positions = product
				.Positions
				.Select(z => new MarketSourcePosition
				{
					Id = z.Id,
					WarehouseName = z.WarehouseName,
					DeliveryInfo = z.DeliveryInfo == null
						? null
						: new DeliveryInfo
						{
							DeliveryDate = z.DeliveryInfo.DeliveryDate,
							DeliveryProbability = z.DeliveryInfo.DeliveryProbability,
							GuaranteedDeliveryDate = z.DeliveryInfo.GuaranteedDeliveryDate,
							OrderTill = z.DeliveryInfo.OrderTill
						},
					PurchaseInfo = z.PurchaseInfo == null
						? null
						: new PurchaseInfo
						{
							AvailableQuantity = z.PurchaseInfo.AvailableQuantity,
							DaysToRefund = z.PurchaseInfo.DaysToRefund,
							MinimumPurchaseQuantity = z.PurchaseInfo.MinimumPurchaseQuantity,
							PartnerWarehouse = z.PurchaseInfo.PartnerWarehouse,
							PriceInfo = new PriceInfo
							{
								CurrencyCode = z.PurchaseInfo.PriceInfo.CurrencyCode,
								Price = z.PurchaseInfo.PriceInfo.Price
							},
							QuantityCoefficient = z.PurchaseInfo.QuantityCoefficient
						}
				})
				.ToList()
		};

	public static IReadOnlyList<MarketSourceProduct> FromContract(
		this IEnumerable<ContractMarketSourceProductDto> products)
		=> products.Select(FromContract).ToList();

	public static IReadOnlyList<ContractMarketSourceProductDto> ToContract(
		this IEnumerable<MarketSourceProduct> products)
		=> products.Select(ToContract).ToList();
}
