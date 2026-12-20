using Application.Common.Interfaces.Lrt;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.Models.Metrics;
using Main.Modules.Jobs.Application.Models.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Main.Modules.Jobs.Application.HostedServices;

public class ExpiredJobsWiperHostedService(
	IServiceScopeFactory scopeFactory,
	ILogger<ExpiredJobsWiperHostedService> logger,
	IOptionsMonitor<LrtExecutorOptions> options,
	IJobsMetrics metrics) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var currentValue = options.CurrentValue;
			var batchIsFull = await Iteration(currentValue, stoppingToken);

			if (!batchIsFull)
				await Task.Delay(JobSignal.PollInterval, stoppingToken);
		}
	}

	private async Task<bool> Iteration(LrtExecutorOptions opt, CancellationToken ct)
	{
		try
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var leaseService = scope.ServiceProvider.GetRequiredService<IJobLeaseService>();
			var cancelledJobs = await leaseService.CancelExpiredJobs(
				opt.MaxExpiredLeaseFailBatchSize,
				ct);

			foreach (var job in cancelledJobs)
				metrics.LeaseExpired(job.SystemName, JobOutcomes.Cancelled);

			if (cancelledJobs.Count > 0)
				logger.LogInformation(
					"Jobs with expired leases and cancellation requests are made 'Cancelled'. Count: {Count}",
					cancelledJobs.Count);

			var jobs = await leaseService.FailExpiredJobsWithoutAttempts(
				opt.MaxExpiredLeaseFailBatchSize,
				ct);

			foreach (var job in jobs)
				metrics.LeaseExpired(job.SystemName, JobOutcomes.Failed);

			if (jobs.Count > 0)
				logger.LogInformation(
					"Jobs with expired leases are made 'Failed'. Count: {Count}",
					jobs.Count);

			return cancelledJobs.Count == opt.MaxExpiredLeaseFailBatchSize ||
				jobs.Count == opt.MaxExpiredLeaseFailBatchSize;
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			metrics.ExecutorError(JobExecutorStages.Wipe);
			logger.LogError(ex, "Expired job wipe failed.");
			return false;
		}
	}
}
