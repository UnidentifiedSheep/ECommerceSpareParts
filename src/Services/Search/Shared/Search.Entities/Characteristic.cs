namespace Search.Entities;

public class Characteristic
{
	public int Id { get; init; }

	public required string Name { get; init; }

	public string NormalizedName { get; init; } = string.Empty;

	public DateTime UpdatedAt { get; init; }
}
