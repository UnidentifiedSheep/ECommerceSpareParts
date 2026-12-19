using Domain.CommonEntities.History;

namespace Application.Common.Models.History;

public sealed record HistoryActivityDto(Guid ChangeSetId, DateTime OccurredAt, Guid? ActorId, EntityHistoryReason Reason)
{
	public string Text { get; init; } = string.Empty;
}
