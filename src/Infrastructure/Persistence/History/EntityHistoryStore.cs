using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using Persistence.Interfaces;

namespace Persistence.History;

public sealed class EntityHistoryStore<TContext>(Func<TContext> contextFactory) : IEntityHistoryStore
	where TContext : DbContext
{
	public Task InsertAsync(
		IReadOnlyCollection<EntityHistory> histories,
		CancellationToken cancellationToken = default)
		=> histories.Count == 0
			? Task.CompletedTask
			: contextFactory().BulkInsertAsync(histories, cancellationToken: cancellationToken);
}
