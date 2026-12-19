using Domain.Keys;

namespace Domain.CommonEntities.History;

public sealed record EntityHistoryReason
{
	private static readonly IReadOnlyDictionary<string, object?> NoValues = new Dictionary<string, object?>();

	private static readonly IReadOnlyDictionary<string, EntityHistoryReference> NoReferences =
		new Dictionary<string, EntityHistoryReference>();

	public EntityHistoryReason(string code)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		Code = code;
	}

	public string Code { get; }
	public IReadOnlyDictionary<string, object?> Values { get; init; } = NoValues;
	public IReadOnlyDictionary<string, EntityHistoryReference> References { get; init; } = NoReferences;

	public EntityHistoryReason With(string name, object? value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		return this with { Values = new Dictionary<string, object?>(Values) { [name] = value } };
	}

	public EntityHistoryReason With<TKey>(string name, HistorySource<TKey> source, TKey? key) where TKey : struct
		=> key.HasValue ? With(name, source, key.Value) : With(name, null);

	public EntityHistoryReason With<TKey>(string name, HistorySource<TKey> source, TKey key) where TKey : notnull
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		ArgumentNullException.ThrowIfNull(source);

		return this with
		{
			References = new Dictionary<string, EntityHistoryReference>(References)
			{
				[name] = new(source.Code, EntityKey.Format(key))
			}
		};
	}
}

public sealed record EntityHistoryReference(string Type, string Key);
