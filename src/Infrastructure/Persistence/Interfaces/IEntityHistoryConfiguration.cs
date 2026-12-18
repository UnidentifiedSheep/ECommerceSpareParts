using Persistence.History;

namespace Persistence.Interfaces;

public interface IEntityHistoryConfiguration<TEntity> where TEntity : class
{
	void Configure(EntityHistoryTypeBuilder<TEntity> builder);
}
