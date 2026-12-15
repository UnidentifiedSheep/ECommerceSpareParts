using Contracts.Interfaces;

namespace Contracts.Characteristics;

public record CharacteristicUpdatedEvent : IKeyedEvent
{
	public required int Id { get; init; }

	public required string Name { get; init; }

	public required string NormalizedName { get; init; }

	public required DateTime UpdatedAt { get; init; }

	public string GetKey() => $"characteristic-updated:{Id}";
}
