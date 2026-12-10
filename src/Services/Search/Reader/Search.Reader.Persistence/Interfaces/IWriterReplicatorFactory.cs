using Lucene.Net.Replicator;

namespace Search.Reader.Persistence.Interfaces;

public interface IWriterReplicatorFactory
{
	IReplicator Create(string indexName);
}
