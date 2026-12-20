using Domain.CommonEntities.Job;
using Main.Modules.Jobs.Application.HostedServices;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.Models.Metrics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Persistence.Context;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.Jobs.Metrics;

public sealed class LrtExecutorMetricsTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	private const string Name = ExecutorTestLrt.LrtName;

	private readonly Mock<IJobsMetrics> _metrics = new();

	[Fact]
	public async Task SucceededJob_RecordsSucceededOutcomeAndQueueWait()
	{
		await AddJobAsync();

		await RunExecutorAsync((job, holderId) =>
		{
			job.Start(holderId);
			job.Succeed(holderId);
		});

		_metrics.Verify(x => x.ExecutionStarted(Name), Times.Once);
		_metrics.Verify(
			x => x.ExecutionFinished(Name, JobOutcomes.Succeeded, It.IsAny<TimeSpan>(), 0),
			Times.Once);
		_metrics.Verify(x => x.QueueWait(Name, It.IsAny<TimeSpan>()), Times.Once);
	}

	[Fact]
	public async Task FailedJobAfterRetries_RecordsFailedOutcomeAndRetryCount()
	{
		await AddJobAsync(maxAttempts: 3);

		await RunExecutorAsync((job, holderId) =>
		{
			job.Start(holderId);
			job.RegisterAttempt(holderId);
			job.RegisterAttempt(holderId);
			job.Fail(holderId, "boom");
		});

		_metrics.Verify(
			x => x.ExecutionFinished(Name, JobOutcomes.Failed, It.IsAny<TimeSpan>(), 2),
			Times.Once);
	}

	[Fact]
	public async Task JobLeftNonTerminal_RecordsAbandonedOutcome()
	{
		await AddJobAsync();

		await RunExecutorAsync((_, _) => { });

		_metrics.Verify(
			x => x.ExecutionFinished(Name, JobOutcomes.Abandoned, It.IsAny<TimeSpan>(), 0),
			Times.Once);
	}

	[Fact]
	public async Task UnhandledRunnerException_RecordsErrorOutcomeAndExecutorError()
	{
		await AddJobAsync();

		await RunExecutorAsync((_, _) => throw new InvalidOperationException("runner failure"));

		_metrics.Verify(
			x => x.ExecutionFinished(Name, JobOutcomes.Error, It.IsAny<TimeSpan>(), 0),
			Times.Once);
		_metrics.Verify(x => x.ExecutorError(JobExecutorStages.Run), Times.Once);
	}

	[Fact]
	public async Task ReacquiredJob_DoesNotRecordQueueWait()
	{
		await AddJobAsync(expiredLease: true);

		await RunExecutorAsync((job, holderId) =>
		{
			job.Start(holderId);
			job.Succeed(holderId);
		});

		_metrics.Verify(
			x => x.ExecutionFinished(Name, JobOutcomes.Succeeded, It.IsAny<TimeSpan>(), 0),
			Times.Once);
		_metrics.Verify(x => x.QueueWait(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never);
	}

	private async Task AddJobAsync(int maxAttempts = 3, bool expiredLease = false)
	{
		var job = SingleRunJob.Create(Name, "{}", maxAttempts);
		if (expiredLease)
			job.AcquireLease(Guid.NewGuid(), TimeSpan.Zero);

		await Context.AddAsync(job, CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		Context.ChangeTracker.Clear();
	}

	private async Task RunExecutorAsync(Action<Job, Guid> work)
	{
		var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		_metrics
			.Setup(x => x.ExecutionFinished(
				It.IsAny<string>(),
				It.IsAny<string>(),
				It.IsAny<TimeSpan>(),
				It.IsAny<int>()))
			.Callback(() => finished.TrySetResult());

		Scope.ServiceProvider.GetRequiredService<ExecutorTestLrt>().Handler = async (jobId, holderId, ct) =>
		{
			using var scope = Sp.CreateScope();
			var context = scope.ServiceProvider.GetRequiredService<UnifiedDbContext>();
			var job = await context.Set<Job>().SingleAsync(x => x.Id == jobId, ct);
			work(job, holderId);
			await context.SaveChangesAsync(ct);
		};

		var executor = ActivatorUtilities.CreateInstance<LrtExecutorHostedService>(
			Scope.ServiceProvider,
			_metrics.Object,
			new JobSignal());

		await executor.StartAsync(CancellationToken);
		try
		{
			await finished.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);
		}
		finally
		{
			await executor.StopAsync(CancellationToken.None);
			executor.Dispose();
		}
	}
}
