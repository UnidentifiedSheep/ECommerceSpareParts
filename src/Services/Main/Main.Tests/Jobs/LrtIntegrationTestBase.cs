using Application.Common;
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Lrt;
using Application.Common.LRT;
using Domain.CommonEntities.Job;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Abstractions.Test;
using Tests.Interfaces.ServiceProvider;

namespace Tests.Jobs;

public abstract class
	LrtIntegrationTestBase<TLrt, TSp, TArgs, TContext> : IntegrationTestBase<TSp, TArgs, TContext>
	where TLrt : class, ILrtNamedObject
	where TSp : IServiceProviderBuilder<TArgs>, new()
	where TArgs : IServiceProviderArgument
	where TContext : DbContext
{
	protected async Task<LrtExecutionResult> ExecuteLrt(
		string inputState = NoneInputState.Json,
		int maxAttempts = 3,
		CancellationToken cancellationToken = default)
	{
		var lrt = ActivatorUtilities.CreateInstance<TLrt>(Scope.ServiceProvider);
		var leaseHolderId = Guid.NewGuid();
		var job = lrt is IMultiStepLrt
			? Scope
				.ServiceProvider
				.GetRequiredService<IJobCreationDispatcher>()
				.Create(
					lrt.SystemName,
					inputState,
					maxAttempts)
			: SingleRunJob.Create(
				lrt.SystemName,
				lrt.ValidateState(inputState),
				maxAttempts);
		job.AcquireLease(leaseHolderId, TimeSpan.FromMinutes(5));

		await Context.AddAsync(job, cancellationToken);
		await Context.SaveChangesAsync(cancellationToken);

		return await RunAsync(lrt, job.Id, leaseHolderId, cancellationToken);
	}

	protected async Task<LrtExecutionResult> ExecuteJob(Guid jobId, CancellationToken cancellationToken = default)
	{
		var lrt = ActivatorUtilities.CreateInstance<TLrt>(Scope.ServiceProvider);
		var leaseHolderId = Guid.NewGuid();
		var job = await Context.Set<Job>().SingleAsync(x => x.Id == jobId, cancellationToken);
		job.AcquireLease(leaseHolderId, TimeSpan.FromMinutes(5));
		await Context.SaveChangesAsync(cancellationToken);

		return await RunAsync(lrt, jobId, leaseHolderId, cancellationToken);
	}

	private async Task<LrtExecutionResult> RunAsync(
		TLrt lrt,
		Guid jobId,
		Guid leaseHolderId,
		CancellationToken cancellationToken)
	{
		await lrt.ExecuteAsync(
			jobId,
			leaseHolderId,
			cancellationToken);

		using var verificationScope = Sp.CreateScope();
		var verificationContext = verificationScope.ServiceProvider.GetRequiredService<TContext>();
		var persistedJob = await verificationContext
			.Set<Job>()
			.AsNoTracking()
			.SingleAsync(x => x.Id == jobId, cancellationToken);

		return new LrtExecutionResult(persistedJob);
	}
}

public sealed record LrtExecutionResult(Job Job)
{
	public TState GetState<TState>() where TState : class
		=> LrtStateSerializer.DeserializeState<TState>(Job.State) ??
			throw new InvalidOperationException(
				$"LRT state could not be deserialized as '{typeof(TState).Name}'.");
}

public sealed record LrtExecutionResult<TState>(LrtExecutionResult Raw) where TState : class
{
	public Job Job => Raw.Job;

	public TState State => Raw.GetState<TState>();
}
