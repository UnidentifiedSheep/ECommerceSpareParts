using Domain.Keys;

namespace Main.Entities.History;

public sealed class ChangeSet
{
	private readonly List<EntityChange> _changes = [];

	private ChangeSet() { }

	public Guid Id { get; private set; }
	public DateTime OccurredAt { get; private set; }
	public Guid? ActorId { get; private set; }
	public IReadOnlyList<EntityChange> Changes => _changes;

	public static ChangeSet Create(DateTime occurredAt, Guid? actorId)
	{
		if (occurredAt.Kind != DateTimeKind.Utc)
			throw new ArgumentException("Occurrence time must be UTC.", nameof(occurredAt));

		return new ChangeSet
		{
			Id = Guid.CreateVersion7(),
			OccurredAt = occurredAt,
			ActorId = actorId
		};
	}

	public EntityChange Record(
		EntityReference entity,
		EntityReference aggregate,
		EntityChangeOperation operation,
		EntityChangeData data)
	{
		var change = EntityChange.Create(
			Id,
			entity,
			aggregate,
			operation,
			data);
		_changes.Add(change);
		return change;
	}
}
