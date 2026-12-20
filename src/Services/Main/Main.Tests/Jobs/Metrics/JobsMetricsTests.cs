using System.Diagnostics.Metrics;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEnums;
using FluentAssertions;
using Main.Modules.Jobs.Application.Models.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Moq;
using Tests.Stubs;

namespace Tests.Jobs.Metrics;

public sealed class JobsMetricsTests : IDisposable
{
	private const string SystemName = "test-job";

	private static readonly DateTimeOffset UtcNow = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

	private readonly ServiceProvider _services;
	private readonly IMeterFactory _meterFactory;
	private readonly JobsMetrics _metrics;

	public JobsMetricsTests()
	{
		_services = new ServiceCollection().AddMetrics().BuildServiceProvider();
		_meterFactory = _services.GetRequiredService<IMeterFactory>();
		var timeProvider = new TestTimeProvider();
		timeProvider.SetUtcNow(UtcNow);
		_metrics = new JobsMetrics(_meterFactory, timeProvider);
	}

	public void Dispose() => _services.Dispose();

	[Fact]
	public void ExecutionStartedAndFinished_BalanceActiveAndRecordOutcome()
	{
		using var started = Collect<long>("jobs.executions.started");
		using var active = Collect<long>("jobs.executions.active");
		using var finished = Collect<long>("jobs.executions.finished");
		using var duration = Collect<double>("jobs.execution.duration");

		_metrics.ExecutionStarted(SystemName);
		_metrics.ExecutionFinished(SystemName, JobOutcomes.Succeeded, TimeSpan.FromSeconds(42), 0);

		started.GetMeasurementSnapshot().Should().ContainSingle()
			.Which.Tags.Should().Contain("job.system_name", SystemName);
		active.GetMeasurementSnapshot().Select(x => x.Value).Should().Equal(1, -1);
		finished.LastMeasurement!.Tags.Should().Contain("job.outcome", JobOutcomes.Succeeded);
		duration.LastMeasurement!.Value.Should().Be(42);
		duration.LastMeasurement.Tags.Should().Contain("job.outcome", JobOutcomes.Succeeded);
		duration.Instrument!.Unit.Should().Be("s");
	}

	[Fact]
	public void ExecutionFinished_WithoutRetries_DoesNotRecordRetries()
	{
		using var retries = Collect<long>("jobs.executions.retries");

		_metrics.ExecutionFinished(SystemName, JobOutcomes.Succeeded, TimeSpan.Zero, 0);

		retries.GetMeasurementSnapshot().Should().BeEmpty();
	}

	[Fact]
	public void ExecutionFinished_WithRetries_RecordsRetryCount()
	{
		using var retries = Collect<long>("jobs.executions.retries");

		_metrics.ExecutionFinished(SystemName, JobOutcomes.Failed, TimeSpan.Zero, 2);

		retries.LastMeasurement!.Value.Should().Be(2);
	}

	[Fact]
	public void NegativeQueueWaitAndScheduleLag_AreClampedToZero()
	{
		using var wait = Collect<double>("jobs.queue.wait");
		using var lag = Collect<double>("jobs.schedule.lag");

		_metrics.QueueWait(SystemName, TimeSpan.FromSeconds(-5));
		_metrics.ScheduleLag(SystemName, TimeSpan.FromSeconds(-5));

		wait.LastMeasurement!.Value.Should().Be(0);
		lag.LastMeasurement!.Value.Should().Be(0);
	}

	[Fact]
	public void LeaseExpiredAndExecutorError_RecordTags()
	{
		using var expired = Collect<long>("jobs.lease.expired");
		using var errors = Collect<long>("jobs.executor.errors");

		_metrics.LeaseExpired(SystemName, JobOutcomes.Failed);
		_metrics.ExecutorError(JobExecutorStages.Run);

		expired.LastMeasurement!.Tags.Should().Contain("job.outcome", JobOutcomes.Failed);
		errors.LastMeasurement!.Tags.Should().Contain("job.executor.stage", JobExecutorStages.Run);
	}

	[Fact]
	public void StateGauges_BeforeUpdate_ReportNothing()
	{
		using var current = Collect<long>("jobs.current");
		using var overdue = Collect<long>("jobs.schedules.overdue");
		using var quotaLimit = Collect<int>("jobs.quota.limit");

		current.RecordObservableInstruments();
		overdue.RecordObservableInstruments();
		quotaLimit.RecordObservableInstruments();

		current.GetMeasurementSnapshot().Should().BeEmpty();
		overdue.GetMeasurementSnapshot().Should().BeEmpty();
		quotaLimit.GetMeasurementSnapshot().Should().BeEmpty();
	}

	[Fact]
	public void StateGauges_AfterUpdate_ReportSnapshot()
	{
		using var current = Collect<long>("jobs.current");
		using var oldest = Collect<double>("jobs.pending.oldest_age");
		using var overdue = Collect<long>("jobs.schedules.overdue");

		_metrics.UpdateState(new JobsStateSnapshot(
			[new JobStatusCount(SystemName, JobStatus.Pending, 7)],
			[new OldestPendingJob(SystemName, UtcNow.UtcDateTime.AddMinutes(-2))],
			3));

		current.RecordObservableInstruments();
		oldest.RecordObservableInstruments();
		overdue.RecordObservableInstruments();

		var count = current.GetMeasurementSnapshot().Should().ContainSingle().Subject;
		count.Value.Should().Be(7);
		count.Tags.Should().Contain("job.system_name", SystemName).And.Contain("job.status", "Pending");
		oldest.LastMeasurement!.Value.Should().Be(120);
		overdue.LastMeasurement!.Value.Should().Be(3);
	}

	[Fact]
	public void QuotaGauges_AfterTrack_ReportLimitAndUsedSlots()
	{
		using var limit = Collect<int>("jobs.quota.limit");
		using var used = Collect<int>("jobs.quota.used");
		var quota = new Mock<ILrtQuotaManager>();
		quota.SetupGet(x => x.SystemName).Returns("default");
		quota.SetupGet(x => x.MaxQuota).Returns(4);
		quota.SetupGet(x => x.AvailableQuota).Returns(1);

		_metrics.TrackQuotas([quota.Object]);
		limit.RecordObservableInstruments();
		used.RecordObservableInstruments();

		limit.LastMeasurement!.Value.Should().Be(4);
		limit.LastMeasurement.Tags.Should().Contain("job.quota", "default");
		used.LastMeasurement!.Value.Should().Be(3);
	}

	private MetricCollector<T> Collect<T>(string instrumentName) where T : struct
		=> new(_meterFactory, JobsMetrics.MeterName, instrumentName);
}
