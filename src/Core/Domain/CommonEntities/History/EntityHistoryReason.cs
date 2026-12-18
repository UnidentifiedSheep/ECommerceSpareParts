using Domain.Keys;

namespace Domain.CommonEntities.History;

public sealed record EntityHistoryReason
{
	public EntityHistoryReason(string code, string? sourceType = null, string? sourceKey = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		if (sourceType is not null || sourceKey is not null)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(sourceType);
			ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
		}

		Code = code;
		SourceType = sourceType;
		SourceKey = sourceKey;
	}

	public string Code { get; }
	public string? SourceType { get; }
	public string? SourceKey { get; }

	public static EntityHistoryReason ForSource<TEntity, TKey>(string code, TKey id)
		where TEntity : Entity<TEntity, TKey> where TKey : notnull
	{
		ArgumentNullException.ThrowIfNull(id);
		return new EntityHistoryReason(
			code,
			typeof(TEntity).Name,
			EntityKey.Format(id));
	}

	public static EntityHistoryReason ForSource<TEntity, TKey>(string code, Entity<TEntity, TKey> source)
		where TEntity : Entity<TEntity, TKey> where TKey : notnull
	{
		ArgumentNullException.ThrowIfNull(source);
		return ForSource<TEntity, TKey>(code, source.GetId());
	}
}
