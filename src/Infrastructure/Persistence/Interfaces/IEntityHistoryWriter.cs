using Persistence.History;

namespace Persistence.Interfaces;

public interface IEntityHistoryWriter
{
	Task WriteAsync(IReadOnlyCollection<EntityHistoryEntry> entries, CancellationToken cancellationToken = default);
}
