using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Repositories;
using Domain.CommonEntities.Job;
using Domain.CommonEnums;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.Models.Metrics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Jobs.Application.HostedServices;

public sealed class JobsMetricsCollectorHostedService(
	IServiceScopeFactory scopeFactory,
	INamedObjectRegistry<ILrtQuotaManager> quotas,
	IJobsMetrics metrics,
	TimeProvider timeProvider,
	ILogger<JobsMetricsCollectorHostedService> logger) : BackgroundService
{
	private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan ScheduleOverdueThreshold = TimeSpan.FromMinutes(1);

	private static readonly JobStatus[] ActiveStatuses =
	[
		JobStatus.Pending,
		JobStatus.Locked,
		JobStatus.Processing,
		JobStatus.CancellationRequested,
		JobStatus.Waiting,
		JobStatus.Blocked
	];

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		metrics.TrackQuotas(quotas.All);

		while (!stoppingToken.IsCancellationRequested)
		{
			await RefreshAsync(stoppingToken);
			await Task.Delay(RefreshInterval, timeProvider, stoppingToken);
		}
	}

	private async Task RefreshAsync(CancellationToken ct)
	{
		try
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var jobs = scope.ServiceProvider.GetRequiredService<IReadRepository<Job, Guid>>().Query;
			var schedules = scope.ServiceProvider.GetRequiredService<IReadRepository<JobSchedule, Guid>>().Query;
			var overdueBefore = timeProvider.GetUtcNow().UtcDateTime - ScheduleOverdueThreshold;

			var counts = await jobs
				.Where(x => ActiveStatuses.Contains(x.Status))
				.GroupBy(x => new { x.SystemName, x.Status })
				.Select(x => new JobStatusCount(x.Key.SystemName, x.Key.Status, x.Count()))
				.ToListAsync(ct);

			var oldestPending = await jobs
				.Where(x => x.Status == JobStatus.Pending && x.MultiStepJobId == null)
				.GroupBy(x => x.SystemName)
				.Select(x => new OldestPendingJob(x.Key, x.Min(j => j.CreatedAt)))
				.ToListAsync(ct);

			var overdueSchedules = await schedules
				.CountAsync(x => x.Enabled && x.NextRunAt != null && x.NextRunAt < overdueBefore, ct);

			metrics.UpdateState(new JobsStateSnapshot(counts, oldestPending, overdueSchedules));
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			metrics.ExecutorError(JobExecutorStages.Metrics);
			logger.LogError(ex, "Jobs metrics snapshot refresh failed.");
		}
	}
}
