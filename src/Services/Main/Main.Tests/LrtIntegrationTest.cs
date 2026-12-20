using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Persistence;
using Application.Common.LRT;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Tests.Jobs;
using Tests.TestContainers.Combined;

namespace Tests;

[Collection("Combined collection")]
public abstract class LrtIntegrationTest<TLrt>(CombinedContainerFixture fixture)
	: LrtIntegrationTestBase<TLrt, ServiceProviderBuilder, ServiceProviderArguments, UnifiedDbContext>
	where TLrt : class, ILrtNamedObject
{
	private TestEnvironmentLease _environmentLease = null!;
	protected IMediator Mediator { get; private set; } = null!;

	public override async ValueTask InitializeAsync()
	{
		_environmentLease = await fixture.AcquireAsync();

		InitializeServiceProvider(
			new ServiceProviderArguments
			{
				PgsqlConnectionString = _environmentLease.Slot.PostgresConnectionString,
				CacheConnectionString = _environmentLease.Slot.RedisConnectionString
			});
		Mediator = Scope.ServiceProvider.GetRequiredService<IMediator>();

		await InitializeDatabaseAsync();
		await LoadLocales();
		await InitializeBasicContexts();
	}

	protected override async Task InitializeBasicContexts()
	{
		var unitOfWork = Scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
		await unitOfWork.ExecuteWithTransaction(
			new TransactionalAttribute(),
			() => base.InitializeBasicContexts());

		Scope.ServiceProvider.GetRequiredService<IDomainEventScope>().Flush();
	}

	public override async ValueTask DisposeAsync()
	{
		await using var lease = _environmentLease;
		using var scope = Scope;
	}
}

public abstract class LrtIntegrationTest<TLrt, TInputState, TState>(CombinedContainerFixture fixture)
	: LrtIntegrationTest<TLrt>(fixture)
	where TLrt : LrtBase<TInputState, TState>
	where TInputState : class, IInputState
	where TState : class
{
	protected async Task<LrtExecutionResult<TState>> ExecuteLrt(TInputState input, int maxAttempts = 3)
		=> new(
			await ExecuteLrt(
				JsonSerializer.Serialize(input),
				maxAttempts,
				CancellationToken));

	protected async Task<LrtExecutionResult<TState>> ExecuteJob(Guid jobId)
		=> new(await ExecuteJob(jobId, CancellationToken));
}
