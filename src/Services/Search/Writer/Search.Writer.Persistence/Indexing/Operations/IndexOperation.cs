namespace Search.Writer.Persistence.Indexing.Operations;

internal abstract class IndexOperation<TEntity> where TEntity : class
{
	private readonly TaskCompletionSource<long> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

	public Task<long> Completion => _completion.Task;

	public abstract long Apply(IndexBatch<TEntity> batch);

	public void Complete(long affected) => _completion.TrySetResult(affected);

	public void Fail(Exception exception) => _completion.TrySetException(exception);
}
