using Domain.Interfaces;

namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryQuery
{
	IEntityHistoryFilter ForAggregate<TAggregate, TKey>(TKey key)
		where TAggregate : IEntity<TKey>
		where TKey : notnull;

	IEntityHistoryFilter ForEntity<TEntity, TKey>(TKey key)
		where TEntity : IEntity<TKey>
		where TKey : notnull;
}
