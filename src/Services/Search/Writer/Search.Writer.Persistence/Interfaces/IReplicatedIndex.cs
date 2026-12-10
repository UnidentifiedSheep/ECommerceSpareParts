using Lucene.Net.Replicator;

namespace Search.Writer.Persistence.Interfaces;

public interface IReplicatedIndex
{
	string Name { get; }

	IReplicator Replicator { get; }

	bool IsRunning { get; }
}
