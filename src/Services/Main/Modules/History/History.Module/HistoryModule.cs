using Application.Common.Host;
using Main.Modules.History.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Main.Modules.History;

public sealed class HistoryModule : ModuleBase
{
	public override void ConfigureServices(IServiceCollection services, IConfiguration configuration)
		=> services.AddHistoryPersistence();
}
