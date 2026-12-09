using System.Globalization;
using System.Reflection;
using FluentAssertions;
using Locan.Core.Exceptions;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Locan.Core.LocalizableMessages;
using Microsoft.Extensions.DependencyInjection;
using Notification.Core.Interfaces.Notification;
using SchemaGeneration.Abstractions;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;
using SchemaGeneration.Abstractions.Models;

namespace Tests.LocalizationTests;

public sealed class LocalizationCoverageTests : ServiceTest
{
	private static readonly Lazy<IReadOnlyList<Assembly>> SolutionAssemblies = new(LoadSolutionAssemblies);

	public static TheoryData<string> Cultures => ["en", "ru", "tr"];

	[Theory]
	[MemberData(nameof(Cultures))]
	public void GeneratedMessages_ExistInEveryCulture(string culture)
	{
		var keys = SolutionAssemblies.Value
			.SelectMany(GetLoadableTypes)
			.Where(type => type is { IsClass: true, IsAbstract: false } &&
				typeof(ILocalizableMessage).IsAssignableFrom(type))
			.Select(type => type.GetField("Key", BindingFlags.Public | BindingFlags.Static))
			.Where(field => field?.FieldType == typeof(string))
			.Select(field => (string)field!.GetValue(null)!)
			.Distinct()
			.ToList();
		keys.Should().NotBeEmpty();

		ShouldHaveNoMissingKeys(keys, culture);
	}

	[Theory]
	[MemberData(nameof(Cultures))]
	public void SchemaKeys_ExistInEveryCulture(string culture)
	{
		var generator = Services.GetRequiredKeyedService<ISchemaGenerator>(SchemaGeneratorKind.Raw);
		var keys = SolutionAssemblies.Value
			.SelectMany(GetLoadableTypes)
			.Where(HasSchemaMetadata)
			.SelectMany(type => CollectKeys(generator.Generate(type)))
			.Distinct()
			.ToList();
		keys.Should().NotBeEmpty();

		ShouldHaveNoMissingKeys(keys, culture);
	}

	[Theory]
	[MemberData(nameof(Cultures))]
	public void StringKeysUsedInCode_ExistInEveryCulture(string culture)
	{
		var keys = Services.GetServices<INotificationChannel>()
			.Select(channel => $"{channel.SystemName}Channel")
			.Append("row.is.out.dated")
			.Distinct()
			.ToList();

		ShouldHaveNoMissingKeys(keys, culture);
	}

	private void ShouldHaveNoMissingKeys(IEnumerable<string> keys, string culture)
	{
		var missing = MissingKeys(keys, culture);
		missing.Should().BeEmpty("these keys have no '{0}' localization: {1}", culture, string.Join(", ", missing));
	}

	private List<string> MissingKeys(IEnumerable<string> keys, string culture)
	{
		var localizer = Services.GetRequiredService<ILocalizer>();
		var cultureInfo = CultureInfo.GetCultureInfo(culture);
		return keys.Where(key => !Exists(localizer, key, cultureInfo)).Order(StringComparer.Ordinal).ToList();
	}

	private static bool Exists(ILocalizer localizer, string key, CultureInfo culture)
	{
		try
		{
			localizer.Get(new LocalizableMessage(key), culture);
			return true;
		}
		catch (MessageTemplateNotFoundException)
		{
			return false;
		}
		catch (PlaceholderValueNotFoundException)
		{
			return true;
		}
	}

	private static bool HasSchemaMetadata(Type type)
		=> type is { IsClass: true, IsGenericTypeDefinition: false } &&
			(type.GetCustomAttribute<CsvSchemaAttribute>() is not null ||
				type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
					.Any(property => property.GetCustomAttribute<SchemaFieldLabelAttribute>() is not null ||
						property.GetCustomAttribute<SchemaFieldDescriptionAttribute>() is not null));

	private static IEnumerable<string> CollectKeys(ObjectSchema schema)
		=> schema.Fields
			.SelectMany(field => new[] { field.LabelKey, field.DescriptionKey }
				.Concat(field.NestedSchema is null ? [] : CollectKeys(field.NestedSchema)))
			.Concat(schema.CsvSchema?.Columns.SelectMany(column => new[] { column.LabelKey, column.DescriptionKey }) ?? [])
			.Where(key => !string.IsNullOrWhiteSpace(key))
			.Select(key => key!);

	private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
	{
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException exception)
		{
			return exception.Types.OfType<Type>();
		}
	}

	private static IReadOnlyList<Assembly> LoadSolutionAssemblies()
	{
		var locanCore = typeof(ILocalizableMessage).Assembly.GetName().Name;
		var testAssembly = typeof(LocalizationCoverageTests).Assembly.GetName().Name;

		return Directory.GetFiles(AppContext.BaseDirectory, "*.dll")
			.Select(AssemblyName.GetAssemblyName)
			.Where(name => name.Name is not null &&
				!name.Name.StartsWith("Locan", StringComparison.Ordinal) &&
				name.Name != testAssembly &&
				name.Name != "Test.Common")
			.Select(TryLoad)
			.OfType<Assembly>()
			.Where(assembly => assembly.GetReferencedAssemblies().Any(reference => reference.Name == locanCore))
			.ToList();
	}

	private static Assembly? TryLoad(AssemblyName name)
	{
		try
		{
			return Assembly.Load(name);
		}
		catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
		{
			return null;
		}
	}
}
