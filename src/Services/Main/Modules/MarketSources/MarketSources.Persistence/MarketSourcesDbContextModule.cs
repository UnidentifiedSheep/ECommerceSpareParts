using Domain.CommonEntities;
using Main.Entities.MarketSources.Settings.MarketSource;
using Main.Entities.Suppliers.Settings.MarketSource;
using Microsoft.EntityFrameworkCore;
using Persistence.Interfaces;

namespace Main.Modules.MarketSources.Persistence;

public sealed class MarketSourcesDbContextModule : IDbContextModule
{
	public void Configure(ModelBuilder modelBuilder)
		=> modelBuilder
			.Entity<Setting>()
			.HasDiscriminator(e => e.Key)
			.HasValue<FavoritSupplierSetting>(FavoritSupplierSetting.SettingName)
			.HasValue<TmtrSupplierSetting>(TmtrSupplierSetting.SettingName)
			.HasValue<ArmtekSupplierSetting>(ArmtekSupplierSetting.SettingName)
			.HasValue<TruckDriveCompetitorSetting>(TruckDriveCompetitorSetting.SettingName);
}
