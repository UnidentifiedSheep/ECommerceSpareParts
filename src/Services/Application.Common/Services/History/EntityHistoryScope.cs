using Application.Common.Interfaces.History;

namespace Application.Common.Services.History;

public sealed class EntityHistoryScope : IEntityHistoryScope
{
	public Guid ChangeSetId { get; private set; } = Guid.CreateVersion7();

	public void Reset() => ChangeSetId = Guid.CreateVersion7();
}
