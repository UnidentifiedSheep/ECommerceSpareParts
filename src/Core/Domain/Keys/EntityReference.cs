using System.Runtime.CompilerServices;
using Domain.Interfaces;

namespace Domain.Keys;

public sealed record EntityReference
{
	private EntityReference(string type, string key)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(type);
		ArgumentException.ThrowIfNullOrWhiteSpace(key);
		Type = type;
		Key = key;
	}

	public string Type { get; }
	public string Key { get; }

	public static EntityReference For<TEntity, TKey>(TKey key)
		where TEntity : IEntity<TKey>
		where TKey : notnull
		=> For(typeof(TEntity), key);

	public static EntityReference For<TEntity>(TEntity entity)
		where TEntity : IEntity
	{
		ArgumentNullException.ThrowIfNull(entity);
		return For(typeof(TEntity), entity.GetId());
	}

	public static EntityReference For(Type entityType, object? key)
	{
		ArgumentNullException.ThrowIfNull(entityType);
		if (IsEmpty(key))
			throw new ArgumentException($"Key of '{entityType.Name}' is not assigned.", nameof(key));
		return new EntityReference(NameOf(entityType), EntityKey.Format(key!));
	}

	public static string NameOf(Type entityType)
	{
		ArgumentNullException.ThrowIfNull(entityType);
		return entityType.Name;
	}

	public static EntityReference Restore(string type, string key) => new(type, key);

	private static bool IsEmpty(object? key) => key switch
	{
		null => true,
		string text => string.IsNullOrWhiteSpace(text),
		ICompositeKey or ITuple => false,
		_ => key.GetType().IsValueType && key.Equals(RuntimeHelpers.GetUninitializedObject(key.GetType()))
	};
}
