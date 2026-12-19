namespace Main.Modules.History.Abstractions.Models;

public sealed record HistoryChangeSetReadModel
{
	public required Guid Id { get; init; }
	public required DateTime OccurredAt { get; init; }
	public required Guid? ActorId { get; init; }
	public required IReadOnlyList<HistoryEntryReadModel> Entries { get; init; }
}
