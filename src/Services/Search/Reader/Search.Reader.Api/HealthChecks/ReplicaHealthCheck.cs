using Microsoft.Extensions.Diagnostics.HealthChecks;
using Search.Reader.Persistence.Interfaces;

namespace Search.Reader.Api.HealthChecks;

internal sealed class ReplicaHealthCheck(IEnumerable<IReplicaIndex> indexes) : IHealthCheck
{
	public Task<HealthCheckResult> CheckHealthAsync(
		HealthCheckContext context,
		CancellationToken cancellationToken = default)
	{
		var pending = indexes.Where(index => !index.IsReady).Select(index => index.Name).ToArray();
		return Task.FromResult(pending.Length == 0
			? HealthCheckResult.Healthy()
			: HealthCheckResult.Unhealthy($"Indexes are not replicated yet: {string.Join(", ", pending)}."));
	}
}
