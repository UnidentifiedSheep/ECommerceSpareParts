using Lucene.Net.Index;

namespace Search.Writer.Persistence.Indexing.Operations;

internal sealed class MergeOperation<TEntity>(IReadOnlyCollection<(Term Id, Func<TEntity?, TEntity?> Merge)> merges)
	: IndexOperation<TEntity> where TEntity : class
{
	public override long Apply(IndexBatch<TEntity> batch)
	{
		long changed = 0;
		foreach (var (id, merge) in merges)
		{
			if (merge(batch.Get(id)) is not { } merged) continue;
			batch.Put(merged);
			changed++;
		}

		return changed;
	}
}
