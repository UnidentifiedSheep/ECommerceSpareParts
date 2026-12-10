using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Indexing.Operations;

namespace Search.Writer.Persistence.Writers;

internal sealed class ProducerIndexWriter(IndexHost<Producer> index, ProducerIndexSchema schema) : IProducerIndexWriter
{
	public Task Upsert(IReadOnlyCollection<Producer> producers, CancellationToken cancellationToken = default)
		=> producers.Count == 0
			? Task.CompletedTask
			: index.Enqueue(new UpsertOperation<Producer>(producers.DistinctBy(x => x.Id).ToArray()), cancellationToken);

	public Task Delete(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
		=> ids.Count == 0
			? Task.CompletedTask
			: index.Enqueue(
				new DeleteOperation<Producer>(ids.Distinct().Select(schema.Id.Term).ToArray()),
				cancellationToken);
}
