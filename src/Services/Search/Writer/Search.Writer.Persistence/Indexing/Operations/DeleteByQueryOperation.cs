using Lucene.Net.Search;

namespace Search.Writer.Persistence.Indexing.Operations;

internal sealed class DeleteByQueryOperation<TEntity>(Query query) : IndexOperation<TEntity> where TEntity : class
{
	public override long Apply(IndexBatch<TEntity> batch) => batch.DeleteByQuery(query);
}
