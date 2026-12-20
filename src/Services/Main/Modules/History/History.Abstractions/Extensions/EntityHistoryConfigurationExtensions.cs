using System.Reflection;
using Main.Modules.History.Abstractions.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Main.Modules.History.Abstractions.Extensions;

public static class EntityHistoryConfigurationExtensions
{
	public static IServiceCollection AddEntityHistoryConfigurations(this IServiceCollection services, Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(assembly);

		var configurations = assembly.GetTypes()
			.Where(type => type is { IsClass: true, IsAbstract: false } &&
				type.GetInterfaces().Any(contract => contract.IsGenericType &&
					contract.GetGenericTypeDefinition() == typeof(IEntityHistoryConfiguration<,>)));
		foreach (var configuration in configurations)
			services.TryAddEnumerable(
				ServiceDescriptor.Singleton(typeof(IEntityHistoryConfiguration), configuration));

		return services;
	}
}
