using System.Diagnostics.CodeAnalysis;
using Persistence.Interfaces;

namespace Persistence.History;

public sealed class EntityHistoryRegistry : IEntityHistoryRegistry
{
	private readonly Dictionary<Type, EntityHistoryTypeOptions> _types = [];

	public EntityHistoryRegistry(IEnumerable<EntityHistoryTypeOptions> types)
	{
		foreach (var type in types)
		{
			if (!_types.TryAdd(type.ClrType, type))
				throw new InvalidOperationException(
					$"Entity history for {type.ClrType.Name} is configured more than once.");
		}
	}

	public bool TryGet(Type clrType, [NotNullWhen(true)] out EntityHistoryTypeOptions? options)
	{
		for (var type = clrType; type is not null; type = type.BaseType)
		{
			if (_types.TryGetValue(type, out options))
				return true;
		}

		options = null;
		return false;
	}
}
