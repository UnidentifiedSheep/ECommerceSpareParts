using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Locan.Core.Interfaces;
using Locan.Core.LocalizableMessages;

namespace Main.Entities.History.Serialization;

public sealed class LocalizableMessageJsonConverter : JsonConverter<ILocalizableMessage>
{
	public override ILocalizableMessage Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		using var document = JsonDocument.ParseValue(ref reader);
		var root = document.RootElement;
		var message = new LocalizableMessage(root.GetProperty("key").GetString()!);
		foreach (var property in root.GetProperty("values").EnumerateObject())
		{
			var format = property.Value.TryGetProperty("format", out var stored) ? stored.GetString() : null;
			message.WithValue(property.Name, ReadValue(property.Value), format);
		}

		return message;
	}

	public override void Write(Utf8JsonWriter writer, ILocalizableMessage value, JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		writer.WriteString("key", value.MessageKey);
		writer.WriteStartObject("values");
		foreach (var (name, messageValue) in value.Values)
		{
			writer.WriteStartObject(name);
			WriteValue(writer, messageValue.Value);
			if (messageValue.Format is not null)
				writer.WriteString("format", messageValue.Format);
			writer.WriteEndObject();
		}

		writer.WriteEndObject();
		writer.WriteEndObject();
	}

	private static void WriteValue(Utf8JsonWriter writer, object? value)
	{
		var code = value is null ? TypeCode.Empty : Type.GetTypeCode(value.GetType());
		writer.WriteString("type", code.ToString());
		writer.WritePropertyName("value");
		switch (value)
		{
			case null: writer.WriteNullValue(); break;
			case bool v: writer.WriteBooleanValue(v); break;
			case byte v: writer.WriteNumberValue(v); break;
			case sbyte v: writer.WriteNumberValue(v); break;
			case short v: writer.WriteNumberValue(v); break;
			case ushort v: writer.WriteNumberValue(v); break;
			case int v: writer.WriteNumberValue(v); break;
			case uint v: writer.WriteNumberValue(v); break;
			case long v: writer.WriteNumberValue(v); break;
			case ulong v: writer.WriteNumberValue(v); break;
			case float v: writer.WriteNumberValue(v); break;
			case double v: writer.WriteNumberValue(v); break;
			case decimal v: writer.WriteNumberValue(v); break;
			case char v: writer.WriteStringValue(v.ToString()); break;
			case string v: writer.WriteStringValue(v); break;
			case DateTime v: writer.WriteStringValue(v.ToString("O", CultureInfo.InvariantCulture)); break;
			default: throw new NotSupportedException($"Value type '{value.GetType()}' is not supported.");
		}
	}

	private static object? ReadValue(JsonElement element)
	{
		var value = element.GetProperty("value");
		return Enum.Parse<TypeCode>(element.GetProperty("type").GetString()!) switch
		{
			TypeCode.Empty => null,
			TypeCode.Boolean => value.GetBoolean(),
			TypeCode.Byte => value.GetByte(),
			TypeCode.SByte => value.GetSByte(),
			TypeCode.Int16 => value.GetInt16(),
			TypeCode.UInt16 => value.GetUInt16(),
			TypeCode.Int32 => value.GetInt32(),
			TypeCode.UInt32 => value.GetUInt32(),
			TypeCode.Int64 => value.GetInt64(),
			TypeCode.UInt64 => value.GetUInt64(),
			TypeCode.Single => value.GetSingle(),
			TypeCode.Double => value.GetDouble(),
			TypeCode.Decimal => value.GetDecimal(),
			TypeCode.Char => value.GetString()![0],
			TypeCode.String => value.GetString(),
			TypeCode.DateTime => DateTime.Parse(value.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
			var code => throw new NotSupportedException($"Value type '{code}' is not supported.")
		};
	}
}
