using Search.Entities;

namespace Search.Writer.Application.Interfaces;

public interface ICatalogueCandidateIndexWriter
{
	Task Upsert(IReadOnlyCollection<CatalogueCandidate> candidates, CancellationToken cancellationToken = default);

	Task Delete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
