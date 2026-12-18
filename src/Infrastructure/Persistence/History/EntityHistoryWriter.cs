using Application.Common.Interfaces.History;
using Microsoft.EntityFrameworkCore;
using Persistence.Interfaces;
using Security.Core.Interfaces;

namespace Persistence.History;

public sealed class EntityHistoryWriter<TContext>(
	Func<TContext> contextFactory,
	IUserContext userContext,
	IEntityHistoryScope historyScope,
	IEntityHistoryStore store,
	TimeProvider timeProvider) : IEntityHistoryWriter where TContext : DbContext
{
	public Task WriteAsync(
		IReadOnlyCollection<EntityHistoryEntry> entries,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(entries);
		if (entries.Count == 0)
			return Task.CompletedTask;

		if (contextFactory().Database.CurrentTransaction is null)
			throw new InvalidOperationException("Entity history must be written inside a transaction.");

		var occurredAt = timeProvider.GetUtcNow().UtcDateTime;
		var histories = entries
			.Select(entry => EntityHistory.Create(
				entry,
				historyScope.ChangeSetId,
				occurredAt,
				userContext.UserIdOrNull))
			.ToArray();

		return store.InsertAsync(histories, cancellationToken);
	}
}
