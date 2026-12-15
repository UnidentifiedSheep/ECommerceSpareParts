using Contracts.Interfaces;

namespace Contracts.Producer;

public class ProducerUpdatedEvent : IKeyedEvent
{
	public required int Id { get; init; }

	public required string Name { get; init; }

	public string? Description { get; init; }

	public required IReadOnlyList<string> Aliases { get; init; }

	public required DateTime UpdatedAt { get; init; }

	public string GetKey() => $"producer-updated:{Id}";
}
