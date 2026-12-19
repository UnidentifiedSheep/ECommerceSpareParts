namespace Domain.CommonEntities.History;

public sealed class HistorySource<TKey> where TKey : notnull
{
	public HistorySource(string code)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		Code = code;
	}

	public string Code { get; }
}
