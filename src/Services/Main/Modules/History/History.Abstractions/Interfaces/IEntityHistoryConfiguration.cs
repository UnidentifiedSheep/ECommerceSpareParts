namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryConfiguration<TEntity, THistory>
	where TEntity : class
	where THistory : class, new()
{
	void Configure(IEntityHistoryBuilder<TEntity, THistory> builder);
}
