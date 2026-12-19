using Persistence.History;

namespace Persistence.Interfaces;

public interface IEntityHistoryConfiguration<TEntity, THistory>
	where TEntity : class
	where THistory : class, new()
{
	void Configure(EntityHistoryBuilder<TEntity, THistory> builder);
}
