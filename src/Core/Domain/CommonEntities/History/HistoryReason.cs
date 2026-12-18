using Domain.Keys;
using Locan.Core.Interfaces;

namespace Domain.CommonEntities.History;

public sealed class HistoryReason
{
	public HistoryReason(string code, ILocalizableMessage name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentNullException.ThrowIfNull(name);
		Code = code;
		Name = name;
	}

	public string Code { get; }
	public ILocalizableMessage Name { get; }

	public EntityHistoryReason Create() => new(Code);

	public EntityHistoryReason From<TKey>(HistorySource<TKey> source, TKey key) where TKey : notnull
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(key);
		return new EntityHistoryReason(Code, source.Code, EntityKey.Format(key));
	}
}
