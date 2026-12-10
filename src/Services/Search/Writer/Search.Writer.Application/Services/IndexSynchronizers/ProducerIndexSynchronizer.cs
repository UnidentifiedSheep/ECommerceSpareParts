using Search.Entities;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Services.IndexSynchronizers;

public sealed class ProducerIndexSynchronizer(
	IProducerSearchDocumentProvider documentProvider,
	IProducerIndexWriter writer) : IIndexSynchronizer<Producer, int>
{
	public async Task Reindex(IEnumerable<int> ids, CancellationToken cancellationToken = default)
	{
		var producers = await documentProvider.GetByIds(ids, cancellationToken);
		var toDelete = producers.Where(pair => pair.Value is null).Select(pair => pair.Key).ToArray();
		var toUpsert = producers.Values.OfType<Producer>().ToArray();

		await writer.Delete(toDelete, cancellationToken);
		await writer.Upsert(toUpsert, cancellationToken);
	}

	public Task Delete(IEnumerable<int> ids, CancellationToken cancellationToken = default)
		=> writer.Delete(ids.ToArray(), cancellationToken);
}
