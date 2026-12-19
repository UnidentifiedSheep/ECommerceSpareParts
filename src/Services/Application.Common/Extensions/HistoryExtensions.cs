using Application.Common.Interfaces;
using Application.Common.Interfaces.History;
using Application.Common.Services.History;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common.Extensions;

public static class HistoryExtensions
{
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
