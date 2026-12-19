using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Persistence.History;

public sealed record EntityHistoryTypeOptions(
	Type ClrType,
	string EntityType,
	string AggregateType,
	IReadOnlyList<string>? AggregateKeyPath,
	Type HistoryType,
	Func<EntityEntry, EntityHistorySnapshot> Snapshot);

public sealed record EntityHistorySnapshot(object Changes, bool HasChanges);
