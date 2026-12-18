using Persistence.History;

namespace Persistence.Interfaces;

public interface IEntityHistoryStore
{
	Task InsertAsync(IReadOnlyCollection<EntityHistory> histories, CancellationToken cancellationToken = default);
}
