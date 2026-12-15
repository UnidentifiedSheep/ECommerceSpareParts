using Contracts.Interfaces;

namespace Contracts.Producer;

public class ProducerDeletedEvent : IKeyedEvent
{
	public required int Id { get; init; }

	public string GetKey() => $"producer-deleted:{Id}";
}
