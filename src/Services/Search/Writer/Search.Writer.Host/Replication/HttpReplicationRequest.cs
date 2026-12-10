using Lucene.Net.Replicator.Http.Abstractions;

namespace Search.Writer.Host.Replication;

internal sealed class HttpReplicationRequest(HttpRequest request) : IReplicationRequest
{
	public string Path => request.PathBase.Add(request.Path).Value ?? string.Empty;

	public string QueryParam(string name) => request.Query.TryGetValue(name, out var value) ? value.ToString() : null!;
}
