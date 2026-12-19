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
}
