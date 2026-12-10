namespace Search.Writer.Persistence.Indexing.Operations;

internal sealed class UpsertOperation<TEntity>(IReadOnlyCollection<TEntity> entities) : IndexOperation<TEntity>
	where TEntity : class
{
	public override long Apply(IndexBatch<TEntity> batch)
	{
		foreach (var entity in entities)
			batch.Put(entity);
		return entities.Count;
	}
}
