namespace Integrations.TruckDrive.Models;

public record TruckDriveOffersPage
{
	public required TruckDrivePageStatus Status { get; init; }

	public string? ProductName { get; init; }

	public IReadOnlyList<TruckDriveOffer> Offers { get; init; } = [];

	public IReadOnlyList<TruckDriveAnalogue> Analogues { get; init; } = [];
}
