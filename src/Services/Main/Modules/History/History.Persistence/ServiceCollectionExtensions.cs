using Main.Modules.History.Persistence.Interfaces;
using Main.Modules.History.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Extensions;

namespace Main.Modules.History.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddHistoryPersistence(this IServiceCollection services)
		=> services.AddDbContextModule<HistoryDbContextModule>()
			.AddScoped<IChangeSetRepository, ChangeSetRepository>();
}
