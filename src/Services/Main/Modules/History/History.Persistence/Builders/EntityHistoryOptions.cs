using System.Text.Json;
using Locan.Core.Interfaces;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Entities.History;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryOptions
{
	public required Type EntityType { get; init; }
	public required string EntityName { get; init; }
	public required Type HistoryType { get; init; }
	public required Func<JsonElement, IHistoryModel> ReadFields { get; init; }
	public required Type AggregateType { get; init; }
	public required IReadOnlyList<string>? AggregateKeyPath { get; init; }
	public required Func<EntityEntry, EntityChangeOperation, IReadOnlyList<ILocalizableMessage>, EntityChangeData?> Snapshot { get; init; }
}
