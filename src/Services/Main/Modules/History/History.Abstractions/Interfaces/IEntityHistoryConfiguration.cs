namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryConfiguration
{
	TResult Accept<TResult>(IEntityHistoryConfigurationVisitor<TResult> visitor);
}

public interface IEntityHistoryConfiguration<TEntity, THistory> : IEntityHistoryConfiguration
	where TEntity : class
	where THistory : class, IHistoryModel, new()
{
	void Configure(IEntityHistoryBuilder<TEntity, THistory> builder);

	TResult IEntityHistoryConfiguration.Accept<TResult>(IEntityHistoryConfigurationVisitor<TResult> visitor)
		=> visitor.Visit(this);
}
