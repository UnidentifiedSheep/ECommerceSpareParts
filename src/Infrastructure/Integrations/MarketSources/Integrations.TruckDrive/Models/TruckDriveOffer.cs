namespace Integrations.TruckDrive.Models;

public record TruckDriveOffer
{
	public required string StoreId { get; init; }

	public string? StoreName { get; init; }

	public required decimal Price { get; init; }

	public required int Quantity { get; init; }

	public required int QuantityCoefficient { get; init; }

	public int? DeliveryDays { get; init; }
}
