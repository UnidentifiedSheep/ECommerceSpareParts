using Locan.Core.Interfaces;

namespace Domain.CommonEntities.History;

public sealed class HistorySource<TKey> where TKey : notnull
{
	public HistorySource(string code, ILocalizableMessage name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentNullException.ThrowIfNull(name);
		Code = code;
		Name = name;
	}

	public string Code { get; }
	public ILocalizableMessage Name { get; }
}
