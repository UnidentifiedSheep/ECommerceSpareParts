using System.Diagnostics.CodeAnalysis;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryRegistry(IEnumerable<IEntityHistoryConfiguration> configurations) : IEntityHistoryRegistry
{
	private readonly Lazy<IReadOnlyList<EntityHistoryOptions>> _options = new(() =>
	{
		var factory = new EntityHistoryOptionsFactory();
		var options = configurations.Select(configuration => configuration.Accept(factory)).ToArray();
		var shared = options.GroupBy(option => option.HistoryType).FirstOrDefault(group => group.Count() > 1);
		if (shared is not null)
			throw new InvalidOperationException($"History model '{shared.Key.Name}' is configured for several entities.");
		return options;
	});

	private IReadOnlyDictionary<Type, EntityHistoryOptions> ByType => field ??= _options.Value.ToDictionary(option => option.EntityType);

	private IReadOnlyDictionary<string, EntityHistoryOptions> ByName => field ??= _options.Value.ToDictionary(option => option.EntityName);

	public IReadOnlyCollection<Type> HistoryModels => field ??= _options.Value.Select(option => option.HistoryType).ToArray();

	public bool TryGet(Type entityType, [NotNullWhen(true)] out EntityHistoryOptions? options)
		=> ByType.TryGetValue(entityType, out options);

	public bool TryGet(string entityName, [NotNullWhen(true)] out EntityHistoryOptions? options)
		=> ByName.TryGetValue(entityName, out options);
}
