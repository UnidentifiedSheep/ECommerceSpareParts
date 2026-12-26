namespace Integrations.MarketSource.Settings;

public class ArmtekSettings
{
	public IReadOnlyList<ArmtekStoragePoint> Storages { get; init; } = [];

	public ArmtekStoragePoint? FindStorage(string? storageCode)
		=> string.IsNullOrWhiteSpace(storageCode)
			? null
			: Storages.FirstOrDefault(x => string.Equals(
				x.StorageCode.Trim(),
				storageCode.Trim(),
				StringComparison.OrdinalIgnoreCase));
}
