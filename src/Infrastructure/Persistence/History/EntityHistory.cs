using Domain.CommonEntities.History;
using Domain.CommonEnums;

namespace Persistence.History;

public sealed class EntityHistory
{
	private EntityHistory() { }

	public Guid Id { get; private set; }
	public string EntityType { get; private set; } = null!;
	public string EntityKey { get; private set; } = null!;
	public string AggregateType { get; private set; } = null!;
	public string AggregateKey { get; private set; } = null!;
	public EntityHistoryOperation Operation { get; private set; }
	public IReadOnlyDictionary<string, EntityPropertyChange> Changes { get; private set; } = null!;
	public IReadOnlyList<EntityHistoryReason> Reasons { get; private set; } = [];
	public Guid? ActorId { get; private set; }
	public DateTime OccurredAt { get; private set; }
	public Guid ChangeSetId { get; private set; }

	public static EntityHistory Create(
		EntityHistoryEntry entry,
		Guid changeSetId,
		DateTime occurredAt,
		Guid? actorId)
	{
		ArgumentNullException.ThrowIfNull(entry);
		ArgumentException.ThrowIfNullOrWhiteSpace(entry.EntityType);
		ArgumentException.ThrowIfNullOrWhiteSpace(entry.EntityKey);
		ArgumentException.ThrowIfNullOrWhiteSpace(entry.AggregateType);
		ArgumentException.ThrowIfNullOrWhiteSpace(entry.AggregateKey);
		ArgumentNullException.ThrowIfNull(entry.Changes);
		if (!Enum.IsDefined(entry.Operation))
			throw new ArgumentOutOfRangeException(nameof(entry), "Unknown history operation.");
		if (changeSetId == Guid.Empty)
			throw new ArgumentException("Change set ID must not be empty.", nameof(changeSetId));
		if (occurredAt.Kind != DateTimeKind.Utc)
			throw new ArgumentException("Occurrence time must be UTC.", nameof(occurredAt));

		return new EntityHistory
		{
			Id = Guid.CreateVersion7(),
			EntityType = entry.EntityType,
			EntityKey = entry.EntityKey,
			AggregateType = entry.AggregateType,
			AggregateKey = entry.AggregateKey,
			Operation = entry.Operation,
			Changes = entry.Changes,
			Reasons = entry.Reasons?.Distinct().ToArray() ?? [],
			ChangeSetId = changeSetId,
			OccurredAt = occurredAt,
			ActorId = actorId
		};
	}
}
