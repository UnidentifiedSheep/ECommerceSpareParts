namespace Integrations.TruckDrive.Models;

public record TruckDriveAnalogue
{
	public required string Number { get; init; }

	public required string Brand { get; init; }

	public string? ProductName { get; init; }

	public required IReadOnlyList<TruckDriveOffer> Offers { get; init; }
}
