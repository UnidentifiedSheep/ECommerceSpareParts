using Application.Common.Interfaces.Services;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.Models.Metrics;
using Main.Modules.Jobs.Application.Models.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Main.Modules.Jobs.Application.HostedServices;

public class ScheduledJobEnqueuerHostedService(
	IServiceScopeFactory scopeFactory,
	ILogger<ScheduledJobEnqueuerHostedService> logger,
	IOptionsMonitor<ScheduledJobEnqueuerOptions> options,
	IJobsMetrics metrics) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var currentValue = options.CurrentValue;
			var batchIsFull = await Iteration(currentValue, stoppingToken);

			if (!batchIsFull)
				await Task.Delay(currentValue.Delay, stoppingToken);
		}
	}

	private async Task<bool> Iteration(ScheduledJobEnqueuerOptions opt, CancellationToken ct)
	{
		try
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var jobScheduleService = scope.ServiceProvider.GetRequiredService<IJobScheduleService>();

			var queued = await jobScheduleService.QueueDueSchedulesAsync(opt.BatchSize, ct);

			return queued == opt.BatchSize;
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			metrics.ExecutorError(JobExecutorStages.Schedule);
			logger.LogError(ex, "Scheduled job enqueuer failed.");
			return false;
		}
	}
}
