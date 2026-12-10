using Lucene.Net.Replicator;
using Lucene.Net.Replicator.Http;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Reader.Persistence.Interfaces;

namespace Search.Reader.Persistence.Indexing;

internal sealed class HttpWriterReplicatorFactory(
	IHttpClientFactory httpClientFactory,
	IOptions<SearchReaderOptions> options) : IWriterReplicatorFactory
{
	public IReplicator Create(string indexName)
		=> new HttpReplicator(
			$"{options.Value.WriterUrl.TrimEnd('/')}{ReplicationService.REPLICATION_CONTEXT}/{indexName}",
			httpClientFactory.CreateClient(SearchWriterClient.Name));
}
