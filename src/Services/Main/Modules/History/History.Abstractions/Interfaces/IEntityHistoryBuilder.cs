using System.Linq.Expressions;
using Main.Modules.History.Abstractions.Models;

namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryBuilder<TEntity, THistory>
	where TEntity : class
	where THistory : class, IHistoryModel, new()
{
	IEntityHistoryBuilder<TEntity, THistory> BelongsTo<TAggregate>(Expression<Func<TEntity, object?>> keySelector)
		where TAggregate : class;

	IEntityHistoryBuilder<TEntity, THistory> Track<TValue>(
		Expression<Func<THistory, Diff<TValue>?>> target,
		Expression<Func<TEntity, TValue>> source);

	IEntityHistoryBuilder<TEntity, THistory> Describe<TValue>(
		Expression<Func<THistory, TValue>> target,
		Expression<Func<TEntity, TValue>> source);
}
