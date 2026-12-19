using Domain.Keys;

namespace Domain.CommonEntities.History;

public static class HistoryReference
{
	private const char Marker = '\u0001';

	public static string Of<TKey>(HistorySource<TKey> source, TKey key) where TKey : notnull
	{
		ArgumentNullException.ThrowIfNull(source);
		return string.Concat(Marker, source.Code, Marker, EntityKey.Format(key));
	}

	public static string Of<TKey>(HistorySource<TKey> source, TKey? key) where TKey : struct
		=> key.HasValue ? Of(source, key.Value) : string.Empty;

	public static bool TryParse(object? value, out EntityHistoryReference reference)
	{
		reference = null!;
		if (value is not string text || text.Length < 3 || text[0] != Marker)
			return false;

		var separator = text.IndexOf(Marker, 1);
		if (separator < 0)
			return false;

		reference = new EntityHistoryReference(text[1..separator], text[(separator + 1)..]);
		return true;
	}
}
