using System.Diagnostics;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Repositories;
using Domain.CommonEntities.Job;
using Domain.CommonEnums;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.LRT;
using Main.Modules.Jobs.Application.Models.Metrics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Jobs.Application.HostedServices;

public class LrtExecutorHostedService(
	IServiceScopeFactory scopeFactory,
	ILrtQuotaCatalog quotaCatalog,
	IJobSignal jobSignal,
	IJobsMetrics metrics,
	ILogger<LrtExecutorHostedService> logger) : BackgroundService
{
	private static readonly TimeSpan InitialLeaseDuration = TimeSpan.FromMinutes(5);

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		quotaCatalog.Validate();

		while (!stoppingToken.IsCancellationRequested)
		{
			var jobStarted = await Iteration(stoppingToken);

			if (!jobStarted)
				await jobSignal.WaitAsync(JobSignal.PollInterval, stoppingToken);
		}
	}

	private async Task<bool> Iteration(CancellationToken ct)
	{
		try
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var acquirer = scope.ServiceProvider.GetRequiredService<ILrtJobAcquirer>();

			var acquired = await acquirer.AcquireAsync(InitialLeaseDuration, ct);

			foreach (var item in acquired)
				_ = RunJobAndReleaseQuota(item, ct);

			return acquired.Count > 0;
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			metrics.ExecutorError(JobExecutorStages.Acquire);
			logger.LogError(ex, "Job execution failed.");
			return false;
		}
	}

	private async Task RunJobAndReleaseQuota(AcquiredJob item, CancellationToken ct)
	{
		var job = item.Job;
		var lrtQuota = item.Lease;

		if (job is { Kind: JobKind.SingleRun, IsStep: false, Attempts: 1, LockedAt: { } lockedAt })
			metrics.QueueWait(job.SystemName, lockedAt - job.CreatedAt);

		metrics.ExecutionStarted(job.SystemName);
		var startedAt = Stopwatch.GetTimestamp();
		var outcome = JobOutcomes.Abandoned;
		var retries = 0;

		using (lrtQuota)
		{
			try
			{
				await using var scope = scopeFactory.CreateAsyncScope();

				var registry =
					scope.ServiceProvider.GetRequiredService<INamedObjectRegistry<ILrtNamedObject>>();

				await registry
					.GetBySystemName(job.SystemName)
					.ExecuteAsync(
						job.Id,
						lrtQuota.HolderId,
						ct);

				var result = await scope.ServiceProvider
					.GetRequiredService<IReadRepository<Job, Guid>>()
					.Query
					.Where(x => x.Id == job.Id)
					.Select(x => new { x.Status, x.Attempts })
					.FirstOrDefaultAsync(ct);

				if (result is not null)
				{
					outcome = JobOutcomes.FromStatus(result.Status);
					retries = Math.Max(0, result.Attempts - job.Attempts);
				}
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				//ignore
			}
			catch (Exception ex)
			{
				outcome = JobOutcomes.Error;
				metrics.ExecutorError(JobExecutorStages.Run);
				logger.LogError(
					ex,
					"Unhandled LRT runner error. JobId: {JobId}, SystemName: {SystemName}, HolderId: {HolderId}",
					job.Id,
					job.SystemName,
					lrtQuota.HolderId);
			}
			finally
			{
				metrics.ExecutionFinished(
					job.SystemName,
					outcome,
					Stopwatch.GetElapsedTime(startedAt),
					retries);
			}
		}
	}
}
