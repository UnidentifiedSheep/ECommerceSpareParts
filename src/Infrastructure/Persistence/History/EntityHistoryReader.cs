using Application.Common.Extensions;
using Application.Common.Interfaces.History;
using Application.Common.Models;
using Application.Common.Models.History;
using Microsoft.EntityFrameworkCore;

namespace Persistence.History;

public sealed class EntityHistoryReader<TContext>(Func<TContext> contextFactory) : IEntityHistoryReader
	where TContext : DbContext
{
	public async Task<IReadOnlyList<HistoryActivityDto>> GetActivitiesAsync(
		string aggregateType,
		string aggregateKey,
		Pagination pagination,
		CancellationToken cancellationToken = default)
	{
		var histories = contextFactory()
			.Set<EntityHistory>()
			.AsNoTracking()
			.Where(history => history.AggregateType == aggregateType && history.AggregateKey == aggregateKey);

		var changeSetIds = await histories
			.GroupBy(history => history.ChangeSetId)
			.Select(group => new { Id = group.Key, OccurredAt = group.Max(history => history.OccurredAt) })
			.OrderByDescending(changeSet => changeSet.OccurredAt)
			.ThenByDescending(changeSet => changeSet.Id)
			.ApplyPagination(pagination)
			.Select(changeSet => changeSet.Id)
			.ToListAsync(cancellationToken);
		if (changeSetIds.Count == 0)
			return [];

		var rows = await histories
			.Where(history => changeSetIds.Contains(history.ChangeSetId))
			.OrderBy(history => history.Id)
			.ToListAsync(cancellationToken);

		return changeSetIds
			.SelectMany(changeSetId => rows
				.Where(row => row.ChangeSetId == changeSetId)
				.SelectMany(row => row.Reasons.Select(reason => new HistoryActivityDto(
					row.ChangeSetId,
					row.OccurredAt,
					row.ActorId,
					reason))))
			.ToArray();
	}
}
