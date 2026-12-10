using Lucene.Net.Index;

namespace Search.Writer.Persistence.Indexing.Operations;

internal sealed class DeleteOperation<TEntity>(IReadOnlyCollection<Term> ids) : IndexOperation<TEntity>
	where TEntity : class
{
	public override long Apply(IndexBatch<TEntity> batch)
	{
		foreach (var id in ids)
			batch.Delete(id);
		return ids.Count;
	}
}
