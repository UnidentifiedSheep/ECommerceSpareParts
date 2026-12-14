using Lucene.Net.Index;

namespace Search.Writer.Persistence.Interfaces;

public interface IIndexReindexer<TEntity> where TEntity : class
{
	long Reindex(IndexWriter target, string previousDirectory, CancellationToken cancellationToken);
}
