using Microsoft.EntityFrameworkCore;
using Persistence.Interfaces;

namespace Main.Modules.History.Persistence;

public sealed class HistoryDbContextModule : IDbContextModule
{
	public void Configure(ModelBuilder modelBuilder)
		=> modelBuilder.ApplyConfigurationsFromAssembly(typeof(HistoryDbContextModule).Assembly);
}
