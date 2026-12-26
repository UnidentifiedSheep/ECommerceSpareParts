using System.Text.Json;
using System.Text.Json.Serialization;
using MarketSources.Models;

namespace MarketSources.Json;

public sealed class MarketSourceKeyJsonConverter : JsonConverter<MarketSourceKey>
{
	public override MarketSourceKey Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
		=> reader.TokenType == JsonTokenType.String
			? Parse(reader.GetString())
			: throw new JsonException("Market source key must be a string");

	public override void Write(Utf8JsonWriter writer, MarketSourceKey value, JsonSerializerOptions options)
		=> writer.WriteStringValue(value.Value);

	public override MarketSourceKey ReadAsPropertyName(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
		=> Parse(reader.GetString());

	public override void WriteAsPropertyName(
		Utf8JsonWriter writer,
		MarketSourceKey value,
		JsonSerializerOptions options)
		=> writer.WritePropertyName(value.Value);

	private static MarketSourceKey Parse(string? value)
	{
		try
		{
			return new MarketSourceKey(value!);
		}
		catch (ArgumentException exception)
		{
			throw new JsonException(exception.Message, exception);
		}
	}
}
