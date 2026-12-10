using Microsoft.Extensions.Diagnostics.HealthChecks;
using Search.Writer.Persistence.Interfaces;

namespace Search.Writer.Host.HealthChecks;

internal sealed class IndexHealthCheck(IEnumerable<IReplicatedIndex> indexes) : IHealthCheck
{
	public Task<HealthCheckResult> CheckHealthAsync(
		HealthCheckContext context,
		CancellationToken cancellationToken = default)
	{
		var stopped = indexes.Where(index => !index.IsRunning).Select(index => index.Name).ToArray();
		return Task.FromResult(stopped.Length == 0
			? HealthCheckResult.Healthy()
			: HealthCheckResult.Unhealthy($"Index writers are not running: {string.Join(", ", stopped)}."));
	}
}
