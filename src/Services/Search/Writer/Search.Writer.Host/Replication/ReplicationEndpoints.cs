using Lucene.Net.Replicator.Http;
using Microsoft.AspNetCore.Http.Features;
using Search.Writer.Persistence.Interfaces;

namespace Search.Writer.Host.Replication;

internal static class ReplicationEndpoints
{
	public static IServiceCollection AddReplicationService(this IServiceCollection services)
		=> services.AddSingleton(provider => new ReplicationService(
			provider.GetServices<IReplicatedIndex>().ToDictionary(index => index.Name, index => index.Replicator),
			ReplicationService.REPLICATION_CONTEXT));

	public static IEndpointRouteBuilder MapReplication(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapGet(
			$"{ReplicationService.REPLICATION_CONTEXT}/{{index}}/{{action}}",
			(HttpContext context, ReplicationService service) =>
			{
				context.Features.GetRequiredFeature<IHttpBodyControlFeature>().AllowSynchronousIO = true;
				service.Perform(
					new HttpReplicationRequest(context.Request),
					new HttpReplicationResponse(context.Response));
			});

		return endpoints;
	}
}
