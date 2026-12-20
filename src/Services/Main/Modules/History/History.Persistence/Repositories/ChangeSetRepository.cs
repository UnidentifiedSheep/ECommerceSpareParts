using EFCore.BulkExtensions;
using Main.Entities.History;
using Main.Modules.History.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.History.Persistence.Repositories;

public sealed class ChangeSetRepository(UnifiedDbContext context) : IChangeSetRepository
{
	public async Task InsertAsync(ChangeSet changeSet, CancellationToken cancellationToken = default)
	{
		if (changeSet.Changes.Count == 0)
			return;

		await context.Database.ExecuteSqlAsync(
			$"INSERT INTO history.change_sets (id, occurred_at, actor_id) VALUES ({changeSet.Id}, {changeSet.OccurredAt}, {changeSet.ActorId})",
			cancellationToken);
		await context.BulkInsertAsync(changeSet.Changes, cancellationToken: cancellationToken);
	}
}
