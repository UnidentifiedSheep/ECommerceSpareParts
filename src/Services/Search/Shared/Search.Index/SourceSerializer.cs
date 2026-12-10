using System.Text.Json;

namespace Search.Index;

internal static class SourceSerializer
{
	private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

	public static byte[] Serialize<TEntity>(TEntity entity) => JsonSerializer.SerializeToUtf8Bytes(entity, Options);

	public static TEntity? Deserialize<TEntity>(ReadOnlySpan<byte> source)
		=> JsonSerializer.Deserialize<TEntity>(source, Options);
}
