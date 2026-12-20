using Domain.Interfaces;
using Main.Modules.History.Abstractions.Models;

namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryFilter
{
	IEntityHistoryFilter OfEntity<TEntity>() where TEntity : IEntity;

	IEntityHistoryFilter OfOperation(params HistoryOperation[] operations);

	IEntityHistoryFilter Between(DateTime? from, DateTime? to);

	IEntityHistoryFilter ByActor(Guid actorId);

	IQueryable<HistoryChangeSetReadModel> ChangeSets();

	IQueryable<HistoryEntryReadModel> Entries();
}
