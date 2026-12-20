using Domain.Keys;
using Locan.Core.Interfaces;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Modules.History.Abstractions.Models;

public sealed record HistoryEntryReadModel
{
	public required Guid Id { get; init; }
	public required Guid ChangeSetId { get; init; }
	public required DateTime OccurredAt { get; init; }
	public required Guid? ActorId { get; init; }
	public required EntityReference Entity { get; init; }
	public required HistoryOperation Operation { get; init; }
	public required IHistoryModel Fields { get; init; }
	public required IReadOnlyList<ILocalizableMessage> Reasons { get; init; }
}
