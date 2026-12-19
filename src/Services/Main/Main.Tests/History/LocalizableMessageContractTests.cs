using System.Globalization;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Locan;
using Locan.Containers;
using Locan.Core.Interfaces;
using Locan.Core.LocalizableMessages;
using Locan.TemplateRenderers;
using Main.Entities;

namespace Tests.History;

public sealed class LocalizableMessageContractTests
{
	private const string Key = "history.contract";
	private const string ValueName = "Value";

	private static readonly string[] Cultures = ["en", "ru", "tr"];

	private static readonly Localizer Localizer = CreateLocalizer($"Value: {{{ValueName}}}");

	public static TheoryData<string> Samples => new(SampleValues.Keys);

	private static readonly Dictionary<string, (object? Value, string? Format)> SampleValues = new()
	{
		["bool"] = (true, null),
		["byte"] = ((byte)7, "D3"),
		["sbyte"] = ((sbyte)-7, null),
		["short"] = ((short)-1200, "N0"),
		["ushort"] = ((ushort)1200, "N0"),
		["int"] = (1234567, "N0"),
		["uint"] = (4000000000u, "N0"),
		["long"] = (9007199254740993L, "N0"),
		["ulong"] = (ulong.MaxValue, "N0"),
		["float"] = (1.5f, "F2"),
		["double"] = (1234.5678, "F3"),
		["decimal"] = (1234567.891m, "N2"),
		["char"] = ('Ж', null),
		["string"] = ("Иван", null),
		["DateTime"] = (new DateTime(2026, 12, 19, 14, 30, 5, DateTimeKind.Utc), "yyyy-MM-dd HH:mm:ss"),
		["DateTimeWithoutFormat"] = (new DateTime(2026, 12, 19, 14, 30, 5, DateTimeKind.Utc), null),
		["null"] = (null, null)
	};

	[Theory]
	[MemberData(nameof(Samples))]
	public void Roundtrip_KeepsValueTypeAndRendersTheSame(string sample)
	{
		var (value, format) = SampleValues[sample];
		var original = new LocalizableMessage(Key).WithValue(ValueName, value, format);

		var restored = StoredMessage.Read(StoredMessage.Write(original));

		restored.MessageKey.Should().Be(Key);
		restored.Values[ValueName].Format.Should().Be(format);
		restored.Values[ValueName].Value.Should().Be(value);
		restored.Values[ValueName].Value?.GetType().Should().Be(value?.GetType());
		foreach (var culture in Cultures.Select(CultureInfo.GetCultureInfo))
			Localizer.Get(restored, culture).Should().Be(Localizer.Get(original, culture));
	}

	[Fact]
	public void Render_FormatsByRuntimeType_SoTypeMustBeStored()
	{
		var date = new DateTime(2026, 12, 19, 14, 30, 5, DateTimeKind.Utc);
		var typed = new LocalizableMessage(Key).WithValue(ValueName, date, "yyyy-MM-dd");
		var asText = new LocalizableMessage(Key).WithValue(ValueName, date.ToString("O"), "yyyy-MM-dd");

		var culture = CultureInfo.GetCultureInfo("en");
		Localizer.Get(typed, culture).Should().Be("Value: 2026-12-19");
		Localizer.Get(asText, culture).Should().NotBe("Value: 2026-12-19");
	}

	[Fact]
	public void Render_TakesFormatFromMessage_NotFromTranslation()
	{
		var localizer = CreateLocalizer($"Value: {{{ValueName}|decimal|F0}}");
		var message = new LocalizableMessage(Key).WithValue(ValueName, 1.25m, "F1");

		localizer.Get(message, CultureInfo.GetCultureInfo("en")).Should().Be("Value: 1.3");
	}

	[Fact]
	public void TryGet_WithoutStoredValue_ReturnsFalse()
	{
		var message = new LocalizableMessage(Key);

		Localizer.TryGet(message, CultureInfo.GetCultureInfo("en"), out _).Should().BeFalse();
	}

	[Fact]
	public void TryGet_WithUnknownKey_ReturnsFalse()
	{
		var message = new LocalizableMessage("history.contract.renamed").WithValue(ValueName, 1, null);

		Localizer.TryGet(message, CultureInfo.GetCultureInfo("en"), out _).Should().BeFalse();
	}

	[Fact]
	public void GeneratedMessage_ExposesKeyAndTypedValues()
	{
		var message = SettingFieldMaxLengthMessage.Create("name", 4);

		message.MessageKey.Should().Be(SettingFieldMaxLengthMessage.Key);
		message.Values.Should().HaveCount(2);
		message.Values["Field"].Value.Should().BeOfType<string>().Which.Should().Be("name");
		message.Values["MaxLength"].Value.Should().BeOfType<int>().Which.Should().Be(4);

		var restored = StoredMessage.Read(StoredMessage.Write(message));
		restored.MessageKey.Should().Be(message.MessageKey);
		restored.Values.Should().BeEquivalentTo(message.Values);
	}

	[Fact]
	public void Write_UnsupportedValueType_Throws()
	{
		var message = new LocalizableMessage(Key).WithValue(ValueName, Guid.NewGuid(), null);

		var act = () => StoredMessage.Write(message);

		act.Should().Throw<NotSupportedException>();
	}

	private static Localizer CreateLocalizer(string template)
	{
		var provider = new LocalizerContainerProvider();
		provider.SetContainers(
			Cultures
				.Select(culture => new SegmentedLocalizerContainer(
					CultureInfo.GetCultureInfo(culture),
					new Dictionary<string, string> { [Key] = template })));
		return new Localizer(provider, new SegmentedMessageTemplateRenderer());
	}

	private static class StoredMessage
	{
		public static string Write(ILocalizableMessage message)
		{
			using var stream = new MemoryStream();
			using (var writer = new Utf8JsonWriter(stream))
			{
				writer.WriteStartObject();
				writer.WriteString("key", message.MessageKey);
				writer.WriteStartObject("values");
				foreach (var (name, value) in message.Values)
				{
					writer.WriteStartObject(name);
					WriteValue(writer, value.Value);
					if (value.Format is not null)
						writer.WriteString("format", value.Format);
					writer.WriteEndObject();
				}

				writer.WriteEndObject();
				writer.WriteEndObject();
			}

			return Encoding.UTF8.GetString(stream.ToArray());
		}

		public static ILocalizableMessage Read(string json)
		{
			using var document = JsonDocument.Parse(json);
			var root = document.RootElement;
			var message = new LocalizableMessage(root.GetProperty("key").GetString()!);
			foreach (var property in root.GetProperty("values").EnumerateObject())
			{
				var format = property.Value.TryGetProperty("format", out var f) ? f.GetString() : null;
				message.WithValue(property.Name, ReadValue(property.Value), format);
			}

			return message;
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
				TypeCode.DateTime => DateTime.Parse(
					value.GetString()!,
					CultureInfo.InvariantCulture,
					DateTimeStyles.RoundtripKind),
				var code => throw new NotSupportedException($"Value type '{code}' is not supported.")
			};
		}
	}
}
