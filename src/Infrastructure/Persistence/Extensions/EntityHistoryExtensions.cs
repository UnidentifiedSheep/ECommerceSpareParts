using System.Reflection;
using Application.Common.Interfaces.History;
using Application.Common.Services.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Persistence.History;
using Persistence.Interceptors;
using Persistence.Interfaces;

namespace Persistence.Extensions;

public static class EntityHistoryExtensions
{
	public static IServiceCollection AddEntityHistory<TContext>(this IServiceCollection services)
		where TContext : DbContext
	{
		services.TryAddSingleton(TimeProvider.System);
		services.TryAddScoped<IEntityHistoryScope, EntityHistoryScope>();
		services.TryAddSingleton<IEntityHistoryRegistry, EntityHistoryRegistry>();
		services.TryAddScoped<Func<TContext>>(provider => provider.GetRequiredService<TContext>);
		services.TryAddScoped<EntityHistorySaveChangesInterceptor>();
		services.TryAddScoped<IEntityHistoryWriter, EntityHistoryWriter<TContext>>();
		return services;
	}

	public static IServiceCollection AddEntityHistoryConfigurations(
		this IServiceCollection services,
		Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(assembly);
		var build = typeof(EntityHistoryExtensions).GetMethod(
			nameof(BuildOptions),
			BindingFlags.NonPublic | BindingFlags.Static)!;

		foreach (var type in assembly.GetTypes())
		{
			if (type.IsAbstract || type.IsGenericTypeDefinition)
				continue;

			foreach (var contract in type.GetInterfaces())
			{
				if (!contract.IsGenericType ||
					contract.GetGenericTypeDefinition() != typeof(IEntityHistoryConfiguration<,>))
					continue;

				var options = (EntityHistoryTypeOptions)build
					.MakeGenericMethod(contract.GetGenericArguments())
					.Invoke(null, [Activator.CreateInstance(type)])!;
				services.AddSingleton(options);
			}
		}

		return services;
	}

	private static EntityHistoryTypeOptions BuildOptions<TEntity, THistory>(
		IEntityHistoryConfiguration<TEntity, THistory> configuration)
		where TEntity : class
		where THistory : class, new()
	{
		var builder = new EntityHistoryBuilder<TEntity, THistory>();
		configuration.Configure(builder);
		return builder.Build();
	}
}
