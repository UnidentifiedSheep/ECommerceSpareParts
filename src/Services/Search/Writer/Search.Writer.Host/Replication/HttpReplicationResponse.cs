using Lucene.Net.Replicator.Http.Abstractions;

namespace Search.Writer.Host.Replication;

internal sealed class HttpReplicationResponse(HttpResponse response) : IReplicationResponse
{
	public int StatusCode
	{
		get => response.StatusCode;
		set => response.StatusCode = value;
	}

	public Stream Body => response.Body;

	public void Flush() => response.Body.Flush();
}
