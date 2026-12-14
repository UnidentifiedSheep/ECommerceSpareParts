using Contracts.Interfaces;

namespace Contracts.Characteristics;

public record CharacteristicDeletedEvent : IKeyedEvent
{
	public required int Id { get; init; }

	public string GetKey() => $"characteristic-deleted:{Id}";
}
