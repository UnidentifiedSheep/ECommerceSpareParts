using System.Reflection;
using Application.Common.Interfaces;
using Application.Common.Interfaces.History;
using Application.Common.Services.History;
using Domain.CommonEntities.History;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Application.Common.Extensions;

public static class HistoryExtensions
{
	public static IServiceCollection AddHistoryReasons(this IServiceCollection services, Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(assembly);

		var reasons = assembly.GetTypes()
			.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
			.Where(field => field.FieldType == typeof(HistoryReason))
			.Select(field => (HistoryReason)field.GetValue(null)!);
		foreach (var reason in reasons)
			services.AddSingleton(reason);

		return services;
	}

	public static IServiceCollection AddHistoryReferenceResolver<TKey, TInfo>(
		this IServiceCollection services,
		string type,
		Func<TInfo, string?> name)
		where TKey : notnull
		where TInfo : class
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(type);
		services.AddScoped<IHistoryReferenceResolver>(provider => new DisplayHistoryReferenceResolver<TKey, TInfo>(
			type,
			provider.GetRequiredService<IDisplay<TKey, TInfo>>(),
			name));
		return services;
	}
}
