using System.Reflection;
using Domain.CommonEntities.History;
using FluentAssertions;
using Main.Modules.Order.Persistence.Configurations.Order;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Extensions;
using Persistence.History;
using Persistence.Interfaces;

namespace Tests.History;

public sealed class HistoryCatalogTests
{
	private static readonly Lazy<IReadOnlyList<Assembly>> ModuleAssemblies = new(LoadModuleAssemblies);

	[Fact]
	public void ReasonCodes_AreUnique()
	{
		var duplicates = StaticValues<HistoryReason>()
			.GroupBy(reason => reason.Code)
			.Where(group => group.Count() > 1)
			.Select(group => group.Key);

		duplicates.Should().BeEmpty();
	}

	[Fact]
	public void SourceCodes_UseOneKeyType()
	{
		var conflicts = ModuleAssemblies.Value
			.SelectMany(GetLoadableTypes)
			.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
			.Where(field => field.FieldType.IsGenericType &&
				field.FieldType.GetGenericTypeDefinition() == typeof(HistorySource<>))
			.Select(field => (
				Code: (string)field.FieldType.GetProperty(nameof(HistorySource<int>.Code))!
					.GetValue(field.GetValue(null))!,
				KeyType: field.FieldType.GetGenericArguments()[0]))
			.GroupBy(source => source.Code)
			.Where(group => group.Select(source => source.KeyType).Distinct().Count() > 1)
			.Select(group => group.Key);

		conflicts.Should().BeEmpty();
	}

	[Fact]
	public void Catalog_IsNotEmpty()
	{
		StaticValues<HistoryReason>().Should().NotBeEmpty();
	}

	[Fact]
	public void HistoryConfigurations_Build()
	{
		var services = new ServiceCollection();
		foreach (var assembly in ModuleAssemblies.Value)
			services.AddEntityHistoryConfigurations(assembly);
		services.AddSingleton<IEntityHistoryRegistry, EntityHistoryRegistry>();

		using var provider = services.BuildServiceProvider();
		var options = provider.GetServices<EntityHistoryTypeOptions>().ToArray();
		var registry = provider.GetRequiredService<IEntityHistoryRegistry>();

		options.Should().Contain(type => type.ClrType == typeof(Main.Entities.Order.Order.Order));
		registry.TryGet(typeof(Main.Entities.Order.Order.OrderFulfillment), out var fulfillment).Should().BeTrue();
		fulfillment!.AggregateKeyPath.Should().Equal("OrderItem", "OrderId");
		ModuleAssemblies.Value.Should().Contain(typeof(OrderHistoryConfiguration).Assembly);
	}

	private static IEnumerable<T> StaticValues<T>()
		=> ModuleAssemblies.Value
			.SelectMany(GetLoadableTypes)
			.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
			.Where(field => field.FieldType == typeof(T))
			.Select(field => (T)field.GetValue(null)!);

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

	private static IReadOnlyList<Assembly> LoadModuleAssemblies()
		=> Directory.GetFiles(AppContext.BaseDirectory, "Main.Modules.*.dll")
			.Select(path => Assembly.Load(AssemblyName.GetAssemblyName(path)))
			.ToList();
}
