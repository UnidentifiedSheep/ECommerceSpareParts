using System.Reflection;
using System.Text.Json;
using HotChocolate;
using HotChocolate.Language;
using HotChocolate.Types;
using Main.Api.GraphQl.References;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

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
			schema.AddType(typeof(HistoryModelType<>).MakeGenericType(model));
		foreach (var entity in models.SelectMany(Links).Where(link => IsDiff(link.Property.PropertyType)).Select(link => link.Entity).Distinct())
			schema.AddType(RefDiffType(entity));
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

	public static IEnumerable<HistoryLink> Links(Type model)
		=> model.GetProperties()
			.Select(property => (Property: property, Attribute: property.GetCustomAttribute<SchemaDependsOnEntityAttribute>()))
			.Where(x => x.Attribute is not null)
			.Select(x => new HistoryLink(x.Property, Enum.Parse<SchemaEntity>(x.Attribute!.EntityName)));

	public static bool IsDiff(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Diff<>);

	public static string RefName(PropertyInfo property) => JsonNamingPolicy.CamelCase.ConvertName(property.Name) + "Ref";

	public static string RefDiffName(SchemaEntity entity) => $"{GqlReferenceFactory.TypeName(entity)}RefDiff";

	private static ObjectType RefDiffType(SchemaEntity entity)
		=> new(descriptor =>
		{
			var target = new NamedTypeNode(GqlReferenceFactory.TypeName(entity));
			descriptor.Name(RefDiffName(entity));
			descriptor.Field("prev").Type(target).Resolve(context => context.Parent<HistoryRefDiff>().Prev);
			descriptor.Field("new").Type(target).Resolve(context => context.Parent<HistoryRefDiff>().New);
		});

	private static IEnumerable<Type> DiffTypes(Type model)
		=> model.GetProperties()
			.Select(property => property.PropertyType)
			.Where(IsDiff);
}
