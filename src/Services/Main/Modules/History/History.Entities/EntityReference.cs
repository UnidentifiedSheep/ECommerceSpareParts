using Domain.Interfaces;
using Domain.Keys;

namespace Main.Entities.History;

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
		=> For(typeof(TEntity), entity.GetId());

	internal static EntityReference For(Type entityType, object key)
		=> new(entityType.Name, EntityKey.Format(key));

	internal static EntityReference Restore(string type, string key) => new(type, key);
}
