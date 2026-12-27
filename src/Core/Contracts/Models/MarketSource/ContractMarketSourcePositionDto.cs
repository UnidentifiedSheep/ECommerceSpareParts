namespace Contracts.Models.MarketSource;

public record ContractMarketSourcePositionDto
{
	public required string Id { get; init; }

	public string? WarehouseName { get; init; }

	public ContractPurchaseInfoDto? PurchaseInfo { get; init; }

	public ContractDeliveryInfoDto? DeliveryInfo { get; init; }
}
