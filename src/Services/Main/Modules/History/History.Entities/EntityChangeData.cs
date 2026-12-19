using System.Text.Json;
using System.Text.Json.Serialization;
using Locan.Core.Interfaces;
using Main.Entities.History.Serialization;

namespace Main.Entities.History;

public sealed class EntityChangeData
{
	private const string ReasonsProperty = "reasons";
	private const string FieldsProperty = "fields";

	private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
	{
		Converters = { new LocalizableMessageJsonConverter(), new JsonStringEnumConverter() },
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	private EntityChangeData(JsonElement json) => Json = json;

	public JsonElement Json { get; }

	public JsonElement Fields => Json.GetProperty(FieldsProperty);

	public IReadOnlyList<ILocalizableMessage> Reasons
		=> field ??= ReadReasons(Json);

	public static EntityChangeData Create<THistory>(THistory fields, IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class
	{
		ArgumentNullException.ThrowIfNull(fields);
		ArgumentNullException.ThrowIfNull(reasons);

		var json = new Dictionary<string, JsonElement>
		{
			[ReasonsProperty] = JsonSerializer.SerializeToElement(reasons, Options),
			[FieldsProperty] = JsonSerializer.SerializeToElement(fields, Options)
		};
		return new EntityChangeData(JsonSerializer.SerializeToElement(json, Options));
	}

	internal static EntityChangeData Restore(JsonElement json) => new(json);

	internal static THistory ReadFields<THistory>(JsonElement json)
		where THistory : class
		=> json.GetProperty(FieldsProperty).Deserialize<THistory>(Options)!;

	private static IReadOnlyList<ILocalizableMessage> ReadReasons(JsonElement json)
		=> json.GetProperty(ReasonsProperty).Deserialize<ILocalizableMessage[]>(Options)!;
}
