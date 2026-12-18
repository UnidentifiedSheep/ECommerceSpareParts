using System.Text.Json;
using System.Text.Json.Serialization;

namespace Persistence.History;

public static class EntityHistorySerializer
{
	public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() }
	};

	public static string PropertyName(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

	public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

	public static T Deserialize<T>(string json)
		=> JsonSerializer.Deserialize<T>(json, Options)
			?? throw new InvalidOperationException("Entity history JSON must not be null.");
}
