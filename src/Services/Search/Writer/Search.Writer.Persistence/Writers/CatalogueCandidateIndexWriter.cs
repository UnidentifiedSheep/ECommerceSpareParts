using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Indexing.Operations;

namespace Search.Writer.Persistence.Writers;

internal sealed class CatalogueCandidateIndexWriter(
	IndexHost<CatalogueCandidate> index,
	CatalogueCandidateIndexSchema schema) : ICatalogueCandidateIndexWriter
{
	public Task Upsert(IReadOnlyCollection<CatalogueCandidate> candidates, CancellationToken cancellationToken = default)
		=> candidates.Count == 0
			? Task.CompletedTask
			: index.Enqueue(
				new UpsertOperation<CatalogueCandidate>(candidates.DistinctBy(x => x.Id).ToArray()),
				cancellationToken);

	public Task Delete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
		=> ids.Count == 0
			? Task.CompletedTask
			: index.Enqueue(
				new DeleteOperation<CatalogueCandidate>(ids.Distinct().Select(schema.Id.Term).ToArray()),
				cancellationToken);
}
