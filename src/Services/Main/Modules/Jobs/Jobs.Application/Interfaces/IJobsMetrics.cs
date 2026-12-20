using Application.Common.Interfaces.Lrt;
using Main.Modules.Jobs.Application.Models.Metrics;

namespace Main.Modules.Jobs.Application.Interfaces;

public interface IJobsMetrics
{
	void ExecutionStarted(string systemName);

	void ExecutionFinished(
		string systemName,
		string outcome,
		TimeSpan duration,
		int retries);

	void QueueWait(string systemName, TimeSpan wait);

	void ScheduleLag(string systemName, TimeSpan lag);

	void LeaseExpired(string systemName, string outcome);

	void ExecutorError(string stage);

	void UpdateState(JobsStateSnapshot snapshot);

	void TrackQuotas(IEnumerable<ILrtQuotaManager> quotas);
}
