using Lucene.Net.Replicator;
using Microsoft.Extensions.Logging;

namespace Search.Reader.Persistence.Indexing;

internal sealed class LoggingReplicationClient(
	IReplicator replicator,
	IReplicationHandler handler,
	ISourceDirectoryFactory factory,
	string indexName,
	ILogger logger,
	Action onFailure) : ReplicationClient(replicator, handler, factory)
{
	protected override void HandleUpdateException(Exception exception)
	{
		onFailure();
		logger.LogWarning(exception, "Failed to replicate index {IndexName}.", indexName);
	}
}
