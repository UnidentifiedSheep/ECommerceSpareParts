using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Persistence.Builders;
using Main.Modules.History.Persistence.Interceptors;
using Main.Modules.History.Persistence.Interfaces;
using Main.Modules.History.Persistence.Readers;
using Main.Modules.History.Persistence.Repositories;
using Main.Modules.History.Persistence.Scope;
using Main.Modules.History.Persistence.Writers;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Persistence.Extensions;

namespace Main.Modules.History.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddHistoryPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<HistoryDbContextModule>();
		services.TryAddSingleton(TimeProvider.System);
		services.AddSingleton<EntityHistoryRegistry>();
		services.AddSingleton<IEntityHistoryRegistry>(provider => provider.GetRequiredService<EntityHistoryRegistry>());
		services.AddScoped<HistoryScope>();
		services.AddScoped<IChangeSetRepository, ChangeSetRepository>();
		services.AddScoped<IEntityHistoryWriter, EntityHistoryWriter>();
		services.AddScoped<IEntityHistoryQuery, EntityHistoryQuery>();
		services.AddSingleton<HistoryFieldsReader>();
		services.AddScoped<HistorySaveChangesInterceptor>();
		services.AddScoped<HistoryTransactionInterceptor>();
		services.AddScoped<IInterceptor>(provider => provider.GetRequiredService<HistorySaveChangesInterceptor>());
		services.AddScoped<IInterceptor>(provider => provider.GetRequiredService<HistoryTransactionInterceptor>());
		return services;
	}
}
