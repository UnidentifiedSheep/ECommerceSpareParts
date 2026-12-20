using System.Diagnostics;
using System.Diagnostics.Metrics;
using Application.Common.Interfaces.Lrt;
using Main.Modules.Jobs.Application.Interfaces;

namespace Main.Modules.Jobs.Application.Models.Metrics;

public sealed class JobsMetrics : IJobsMetrics
{
	public const string MeterName = "Main.Jobs";

	private const string SystemNameTag = "job.system_name";
	private const string OutcomeTag = "job.outcome";
	private const string StatusTag = "job.status";
	private const string QuotaTag = "job.quota";
	private const string StageTag = "job.executor.stage";

	private static readonly double[] DurationBuckets =
		[0.1, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600, 1800, 3600, 7200, 21600];

	private readonly Counter<long> _started;
	private readonly Counter<long> _finished;
	private readonly Counter<long> _retries;
	private readonly UpDownCounter<long> _active;
	private readonly Histogram<double> _duration;
	private readonly Histogram<double> _queueWait;
	private readonly Histogram<double> _scheduleLag;
	private readonly Counter<long> _leaseExpired;
	private readonly Counter<long> _executorErrors;

	private readonly TimeProvider _timeProvider;

	private volatile JobsStateSnapshot? _state;
	private volatile IReadOnlyList<ILrtQuotaManager> _quotas = [];

	public JobsMetrics(IMeterFactory meterFactory, TimeProvider timeProvider)
	{
		_timeProvider = timeProvider;
		var meter = meterFactory.Create(MeterName);
		var durationAdvice = new InstrumentAdvice<double> { HistogramBucketBoundaries = DurationBuckets };

		_started = meter.CreateCounter<long>(
			"jobs.executions.started",
			"{execution}",
			"Number of started job executions");

		_finished = meter.CreateCounter<long>(
			"jobs.executions.finished",
			"{execution}",
			"Number of finished job executions by outcome");

		_retries = meter.CreateCounter<long>(
			"jobs.executions.retries",
			"{attempt}",
			"Number of in-process retry attempts");

		_active = meter.CreateUpDownCounter<long>(
			"jobs.executions.active",
			"{execution}",
			"Number of job executions in progress");

		_duration = meter.CreateHistogram(
			"jobs.execution.duration",
			"s",
			"Job execution duration",
			advice: durationAdvice);

		_queueWait = meter.CreateHistogram(
			"jobs.queue.wait",
			"s",
			"Time from job creation to its first acquisition",
			advice: durationAdvice);

		_scheduleLag = meter.CreateHistogram(
			"jobs.schedule.lag",
			"s",
			"Delay between scheduled time and actual enqueue",
			advice: durationAdvice);

		_leaseExpired = meter.CreateCounter<long>(
			"jobs.lease.expired",
			"{job}",
			"Number of jobs finalized because their lease expired");

		_executorErrors = meter.CreateCounter<long>(
			"jobs.executor.errors",
			"{error}",
			"Number of job infrastructure failures");

		meter.CreateObservableGauge(
			"jobs.current",
			ObserveStatusCounts,
			"{job}",
			"Number of non-terminal jobs by status");

		meter.CreateObservableGauge(
			"jobs.pending.oldest_age",
			ObserveOldestPending,
			"s",
			"Age of the oldest pending top-level job");

		meter.CreateObservableGauge(
			"jobs.schedules.overdue",
			ObserveOverdueSchedules,
			"{schedule}",
			"Number of enabled schedules that missed their run");

		meter.CreateObservableGauge(
			"jobs.quota.limit",
			() => ObserveQuotas(x => x.MaxQuota),
			"{slot}",
			"Maximum parallel executions per quota on this worker");

		meter.CreateObservableGauge(
			"jobs.quota.used",
			() => ObserveQuotas(x => x.MaxQuota - x.AvailableQuota),
			"{slot}",
			"Occupied execution slots per quota on this worker");
	}

	public void ExecutionStarted(string systemName)
	{
		var tags = SystemNameTags(systemName);
		_started.Add(1, tags);
		_active.Add(1, tags);
	}

	public void ExecutionFinished(
		string systemName,
		string outcome,
		TimeSpan duration,
		int retries)
	{
		var systemTags = SystemNameTags(systemName);
		_active.Add(-1, systemTags);

		if (retries > 0)
			_retries.Add(retries, systemTags);

		var tags = new TagList
		{
			{ SystemNameTag, systemName },
			{ OutcomeTag, outcome }
		};
		_finished.Add(1, tags);
		_duration.Record(duration.TotalSeconds, tags);
	}

	public void QueueWait(string systemName, TimeSpan wait)
		=> _queueWait.Record(Math.Max(0, wait.TotalSeconds), SystemNameTags(systemName));

	public void ScheduleLag(string systemName, TimeSpan lag)
		=> _scheduleLag.Record(Math.Max(0, lag.TotalSeconds), SystemNameTags(systemName));

	public void LeaseExpired(string systemName, string outcome)
		=> _leaseExpired.Add(
			1,
			new TagList
			{
				{ SystemNameTag, systemName },
				{ OutcomeTag, outcome }
			});

	public void ExecutorError(string stage) => _executorErrors.Add(1, new TagList { { StageTag, stage } });

	public void UpdateState(JobsStateSnapshot snapshot)
	{
		ArgumentNullException.ThrowIfNull(snapshot);
		_state = snapshot;
	}

	public void TrackQuotas(IEnumerable<ILrtQuotaManager> quotas)
	{
		ArgumentNullException.ThrowIfNull(quotas);
		_quotas = quotas.ToList();
	}

	private static TagList SystemNameTags(string systemName) => new() { { SystemNameTag, systemName } };

	private IEnumerable<Measurement<long>> ObserveStatusCounts()
		=> _state?.StatusCounts.Select(x => new Measurement<long>(
			x.Count,
			new KeyValuePair<string, object?>(SystemNameTag, x.SystemName),
			new KeyValuePair<string, object?>(StatusTag, x.Status.ToString()))) ?? [];

	private IEnumerable<Measurement<double>> ObserveOldestPending()
	{
		var now = _timeProvider.GetUtcNow().UtcDateTime;
		return _state?.OldestPending.Select(x => new Measurement<double>(
			Math.Max(0, (now - x.CreatedAt).TotalSeconds),
			new KeyValuePair<string, object?>(SystemNameTag, x.SystemName))) ?? [];
	}

	private IEnumerable<Measurement<long>> ObserveOverdueSchedules()
		=> _state is { } state ? [new Measurement<long>(state.OverdueSchedules)] : [];

	private IEnumerable<Measurement<int>> ObserveQuotas(Func<ILrtQuotaManager, int> selector)
		=> _quotas.Select(x => new Measurement<int>(
			selector(x),
			new KeyValuePair<string, object?>(QuotaTag, x.SystemName)));
}
