using Lucene.Net.Index;
using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Indexing.Operations;

namespace Search.Writer.Persistence.Writers;

internal sealed class CharacteristicIndexWriter(IndexHost<Characteristic> index, CharacteristicIndexSchema schema)
	: ICharacteristicIndexWriter
{
	public Task Apply(IReadOnlyCollection<Characteristic> characteristics, CancellationToken cancellationToken = default)
	{
		if (characteristics.Count == 0)
			return Task.CompletedTask;

		var merges = characteristics
			.GroupBy(characteristic => characteristic.Id)
			.Select(group => group.MaxBy(characteristic => characteristic.UpdatedAt)!)
			.Select(incoming => (
				schema.Id.Term(incoming.Id),
				(Func<Characteristic?, Characteristic?>)(current => Merge(current, incoming))))
			.ToArray();

		return index.Enqueue(new MergeOperation<Characteristic>(merges), cancellationToken);
	}

	public Task Delete(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
		=> ids.Count == 0
			? Task.CompletedTask
			: index.Enqueue(
				new DeleteOperation<Characteristic>(ids.Distinct().Select(schema.Id.Term).ToArray()),
				cancellationToken);

	private static Characteristic? Merge(Characteristic? current, Characteristic incoming)
		=> current is not null && current.UpdatedAt > incoming.UpdatedAt ? null : incoming;
}
