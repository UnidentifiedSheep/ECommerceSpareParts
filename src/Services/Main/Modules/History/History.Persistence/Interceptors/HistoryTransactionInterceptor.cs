using System.Data.Common;
using Main.Modules.History.Persistence.Interfaces;
using Main.Modules.History.Persistence.Scope;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Main.Modules.History.Persistence.Interceptors;

internal sealed class HistoryTransactionInterceptor(HistoryScope scope, IServiceProvider services) : DbTransactionInterceptor
{
	public override DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
	{
		scope.Reset();
		return result;
	}

	public override ValueTask<DbTransaction> TransactionStartedAsync(
		DbConnection connection,
		TransactionEndEventData eventData,
		DbTransaction result,
		CancellationToken cancellationToken = default)
	{
		scope.Reset();
		return ValueTask.FromResult(result);
	}

	public override DbTransaction TransactionUsed(DbConnection connection, TransactionEventData eventData, DbTransaction result)
	{
		scope.Reset();
		return result;
	}

	public override ValueTask<DbTransaction> TransactionUsedAsync(
		DbConnection connection,
		TransactionEventData eventData,
		DbTransaction result,
		CancellationToken cancellationToken = default)
	{
		scope.Reset();
		return ValueTask.FromResult(result);
	}

	public override InterceptionResult TransactionCommitting(
		DbTransaction transaction,
		TransactionEventData eventData,
		InterceptionResult result)
	{
		if (scope.Current is { } changeSet)
			services.GetRequiredService<IChangeSetRepository>().InsertAsync(changeSet).GetAwaiter().GetResult();
		return result;
	}

	public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
		DbTransaction transaction,
		TransactionEventData eventData,
		InterceptionResult result,
		CancellationToken cancellationToken = default)
	{
		if (scope.Current is { } changeSet)
			await services.GetRequiredService<IChangeSetRepository>().InsertAsync(changeSet, cancellationToken);
		return result;
	}

	public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) => scope.Reset();

	public override Task TransactionCommittedAsync(
		DbTransaction transaction,
		TransactionEndEventData eventData,
		CancellationToken cancellationToken = default)
	{
		scope.Reset();
		return Task.CompletedTask;
	}

	public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => scope.Reset();

	public override Task TransactionRolledBackAsync(
		DbTransaction transaction,
		TransactionEndEventData eventData,
		CancellationToken cancellationToken = default)
	{
		scope.Reset();
		return Task.CompletedTask;
	}

	public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => scope.Reset();

	public override Task TransactionFailedAsync(
		DbTransaction transaction,
		TransactionErrorEventData eventData,
		CancellationToken cancellationToken = default)
	{
		scope.Reset();
		return Task.CompletedTask;
	}
}
