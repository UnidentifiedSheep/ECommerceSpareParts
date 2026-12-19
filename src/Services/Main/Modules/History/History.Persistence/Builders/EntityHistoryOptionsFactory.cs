using Domain.Interfaces;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryOptionsFactory : IEntityHistoryConfigurationVisitor<EntityHistoryOptions>
{
	public EntityHistoryOptions Visit<TEntity, THistory>(IEntityHistoryConfiguration<TEntity, THistory> configuration)
		where TEntity : class
		where THistory : class, IHistoryModel, new()
	{
		if (!typeof(IEntity).IsAssignableFrom(typeof(TEntity)))
			throw new InvalidOperationException($"History entity '{typeof(TEntity).Name}' must implement {nameof(IEntity)}.");

		var builder = new EntityHistoryBuilder<TEntity, THistory>();
		configuration.Configure(builder);
		return builder.Build();
	}
}
