using Locan.Core.Interfaces;

namespace Domain.CommonEntities.History;

public sealed record EntityHistoryReason
{
	private static readonly IReadOnlyDictionary<string, object?> NoValues = new Dictionary<string, object?>();

	public EntityHistoryReason(string code)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		Code = code;
	}

	public string Code { get; }
	public IReadOnlyDictionary<string, object?> Values { get; init; } = NoValues;

	public static EntityHistoryReason From(ILocalizableMessage message)
	{
		ArgumentNullException.ThrowIfNull(message);
		return new EntityHistoryReason(message.MessageKey)
		{
			Values = message.Values.ToDictionary(pair => pair.Key, pair => pair.Value.Value)
		};
	}
}
