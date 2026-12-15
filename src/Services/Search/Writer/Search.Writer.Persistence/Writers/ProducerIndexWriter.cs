using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Indexing.Operations;

namespace Search.Writer.Persistence.Writers;

internal sealed class ProducerIndexWriter(IndexHost<Producer> index, ProducerIndexSchema schema) : IProducerIndexWriter
{
	public Task Apply(IReadOnlyCollection<Producer> producers, CancellationToken cancellationToken = default)
	{
		if (producers.Count == 0)
			return Task.CompletedTask;

		var merges = producers
			.GroupBy(producer => producer.Id)
			.Select(group => group.MaxBy(producer => producer.UpdatedAt)!)
			.Select(incoming => (
				schema.Id.Term(incoming.Id),
				(Func<Producer?, Producer?>)(current => Merge(current, incoming))))
			.ToArray();

		return index.Enqueue(new MergeOperation<Producer>(merges), cancellationToken);
	}

	public Task Delete(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
		=> ids.Count == 0
			? Task.CompletedTask
			: index.Enqueue(
				new DeleteOperation<Producer>(ids.Distinct().Select(schema.Id.Term).ToArray()),
				cancellationToken);

	private static Producer? Merge(Producer? current, Producer incoming)
		=> current is not null && current.UpdatedAt > incoming.UpdatedAt ? null : incoming;
}
