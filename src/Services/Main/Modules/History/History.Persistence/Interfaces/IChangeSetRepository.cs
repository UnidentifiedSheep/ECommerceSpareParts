using Main.Entities.History;

namespace Main.Modules.History.Persistence.Interfaces;

public interface IChangeSetRepository
{
	Task InsertAsync(ChangeSet changeSet, CancellationToken cancellationToken = default);
}
