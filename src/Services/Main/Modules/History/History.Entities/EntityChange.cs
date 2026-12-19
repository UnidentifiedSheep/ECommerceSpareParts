using Domain.Keys;

namespace Main.Entities.History;

public sealed class EntityChange
{
	private string EntityTypeValue { get; set; } = null!;
	private string EntityKeyValue { get; set; } = null!;
	private string AggregateTypeValue { get; set; } = null!;
	private string AggregateKeyValue { get; set; } = null!;

	private EntityChange() { }

	public Guid Id { get; private set; }
	public Guid ChangeSetId { get; private set; }
	public EntityReference Entity => field ??= EntityReference.Restore(EntityTypeValue, EntityKeyValue);
	public EntityReference Aggregate => field ??= EntityReference.Restore(AggregateTypeValue, AggregateKeyValue);
	public EntityChangeOperation Operation { get; private set; }
	public EntityChangeData Data { get; private set; } = null!;

	internal static EntityChange Create(
		Guid changeSetId,
		EntityReference entity,
		EntityReference aggregate,
		EntityChangeOperation operation,
		EntityChangeData data)
	{
		ArgumentNullException.ThrowIfNull(entity);
		ArgumentNullException.ThrowIfNull(aggregate);
		if (!Enum.IsDefined(operation))
			throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown change operation.");
		ArgumentNullException.ThrowIfNull(data);

		return new EntityChange
		{
			Id = Guid.CreateVersion7(),
			ChangeSetId = changeSetId,
			EntityTypeValue = entity.Type,
			EntityKeyValue = entity.Key,
			AggregateTypeValue = aggregate.Type,
			AggregateKeyValue = aggregate.Key,
			Operation = operation,
			Data = data
		};
	}
}
