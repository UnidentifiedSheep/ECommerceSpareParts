using Lucene.Net.Replicator;

namespace Search.Reader.Persistence.Indexing;

internal sealed class ObservedReplicator(IReplicator inner, Action onPolled) : IReplicator
{
	public void Publish(IRevision revision) => inner.Publish(revision);

	public SessionToken CheckForUpdate(string currentVersion)
	{
		var session = inner.CheckForUpdate(currentVersion);
		onPolled();
		return session;
	}

	public void Release(string sessionId) => inner.Release(sessionId);

	public Stream ObtainFile(string sessionId, string source, string fileName)
		=> inner.ObtainFile(sessionId, source, fileName);

	public void Dispose() => inner.Dispose();
}
