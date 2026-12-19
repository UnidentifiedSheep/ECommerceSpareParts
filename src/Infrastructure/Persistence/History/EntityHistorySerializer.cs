using System.Text.Json;
using System.Text.Json.Serialization;

namespace Persistence.History;

public static class EntityHistorySerializer
{
	public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

	public static string SerializeObject(object value) => JsonSerializer.Serialize(value, value.GetType(), Options);

	public static T Deserialize<T>(string json)
		=> JsonSerializer.Deserialize<T>(json, Options)
			?? throw new InvalidOperationException("Entity history JSON must not be null.");
}
