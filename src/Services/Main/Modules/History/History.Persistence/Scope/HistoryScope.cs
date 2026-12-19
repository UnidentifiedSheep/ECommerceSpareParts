using Main.Entities.History;

namespace Main.Modules.History.Persistence.Scope;

internal sealed class HistoryScope
{
	public ChangeSet? Current { get; private set; }

	public ChangeSet GetOrStart(DateTime occurredAt, Guid? actorId) => Current ??= ChangeSet.Create(occurredAt, actorId);

	public void Reset() => Current = null;
}
