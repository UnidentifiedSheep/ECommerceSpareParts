using System.Diagnostics.CodeAnalysis;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryRegistry(IEnumerable<IEntityHistoryConfiguration> configurations)
{
	private readonly Lazy<IReadOnlyDictionary<Type, EntityHistoryOptions>> _options = new(() =>
	{
		var factory = new EntityHistoryOptionsFactory();
		return configurations
			.Select(configuration => configuration.Accept(factory))
			.ToDictionary(options => options.EntityType);
	});

	public bool TryGet(Type entityType, [NotNullWhen(true)] out EntityHistoryOptions? options)
		=> _options.Value.TryGetValue(entityType, out options);
}
