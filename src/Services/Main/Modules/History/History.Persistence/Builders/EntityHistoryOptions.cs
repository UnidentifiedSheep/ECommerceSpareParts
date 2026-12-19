using Locan.Core.Interfaces;
using Main.Entities.History;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryOptions
{
	public required Type EntityType { get; init; }
	public required Type AggregateType { get; init; }
	public required IReadOnlyList<string>? AggregateKeyPath { get; init; }
	public required Func<EntityEntry, EntityChangeOperation, IReadOnlyList<ILocalizableMessage>, EntityChangeData?> Snapshot { get; init; }
}
