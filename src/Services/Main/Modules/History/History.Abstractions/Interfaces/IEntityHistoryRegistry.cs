namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryRegistry
{
	IReadOnlyCollection<Type> HistoryModels { get; }
}
