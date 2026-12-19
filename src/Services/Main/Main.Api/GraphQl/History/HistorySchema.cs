using HotChocolate;
using HotChocolate.Language;
using HotChocolate.Types;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;

namespace Main.Api.GraphQl.History;

internal static class HistorySchema
{
	public const string FieldsUnion = "HistoryFields";

	private static readonly IReadOnlyDictionary<Type, string> ScalarNames = new Dictionary<Type, string>
	{
		[typeof(bool)] = "Boolean",
		[typeof(int)] = "Int",
		[typeof(long)] = "Long",
		[typeof(decimal)] = "Decimal",
		[typeof(double)] = "Float",
		[typeof(Guid)] = "Uuid",
		[typeof(string)] = "String",
		[typeof(DateTime)] = "DateTime"
	};

	public static void Configure(IEntityHistoryRegistry registry, ISchemaBuilder schema)
	{
		var models = registry.HistoryModels.OrderBy(model => model.Name, StringComparer.Ordinal).ToArray();
		foreach (var diff in models.SelectMany(DiffTypes).Distinct())
			schema.AddType(typeof(HistoryDiffType<>).MakeGenericType(diff.GetGenericArguments()[0]));
		foreach (var model in models)
			schema.AddType(typeof(ObjectType<>).MakeGenericType(model));
		schema.AddType<UnknownHistoryType>();
		schema.AddUnionType(union =>
		{
			union.Name(FieldsUnion);
			foreach (var model in models)
				union.Type(new NamedTypeNode(model.Name));
			union.Type(new NamedTypeNode("UnknownHistory"));
		});
	}

	public static string DiffName(Type valueType)
	{
		var type = Nullable.GetUnderlyingType(valueType) ?? valueType;
		var name = ScalarNames.TryGetValue(type, out var scalar) ? scalar : type.Name;
		return $"{name}Diff";
	}

	private static IEnumerable<Type> DiffTypes(Type model)
		=> model.GetProperties()
			.Select(property => property.PropertyType)
			.Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Diff<>));
}
