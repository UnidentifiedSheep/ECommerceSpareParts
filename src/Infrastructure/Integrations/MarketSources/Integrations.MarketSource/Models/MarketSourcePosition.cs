namespace Integrations.MarketSource.Models;

public record MarketSourcePosition
{
	public required string Id { get; init; }

	public PurchaseInfo? PurchaseInfo { get; init; }

	public DeliveryInfo? DeliveryInfo { get; init; }
}
