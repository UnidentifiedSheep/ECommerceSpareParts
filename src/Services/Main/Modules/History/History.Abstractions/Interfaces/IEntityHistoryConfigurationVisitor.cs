namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryConfigurationVisitor<out TResult>
{
	TResult Visit<TEntity, THistory>(IEntityHistoryConfiguration<TEntity, THistory> configuration)
		where TEntity : class
		where THistory : class, IHistoryModel, new();
}
