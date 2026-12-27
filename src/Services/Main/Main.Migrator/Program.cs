using Api.Common;
using Common;
using Main.Migrator;
using Main.Migrator.DataSeeds;
using Main.Modules.Analytics.Persistence;
using Main.Modules.Balance.Persistence;
using Main.Modules.Logistics.Persistence;
using Main.Modules.Cart.Persistence;
using Main.Modules.Currency.Persistence;
using Main.Modules.Documents.Persistence;
using Main.Modules.History.Persistence;
using Main.Modules.Identity.Persistence;
using Main.Modules.Jobs.Persistence;
using Main.Modules.Notifications.Persistence;
using Main.Modules.Order.Persistence;
using Main.Modules.Organization.Persistence;
using Main.Modules.Platform.Persistence;
using Main.Modules.Product.Persistence;
using Main.Modules.Purchase.Persistence;
using Main.Modules.Sale.Persistence;
using Main.Modules.Storage.Persistence;
using Main.Modules.MarketSources.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Persistence;
using Persistence.Common;
using Persistence.Context;
using Persistence.Extensions;
using Persistence.Interfaces;
using Persistence.Relations;
using Pricing.Persistence;
using Security.Core.Interfaces;
using Security.Models;
using Security.Services;

var builder = Host
	.CreateDefaultBuilder(args)
	.ConfigureAppConfiguration((_, config) =>
		config
			.AddMigratorSettingsFromJsons("main.settings")
			.AddMigratorSettingsFromJsons("main.settings", "/app/configs"));

var seedingRequested = false;

builder.ConfigureServices((context, services) =>
{
	services.AddDatabaseOptions();

	var seedValue = context.Configuration.GetValue<bool?>("Seed");
	seedingRequested = seedValue == true;

	//add db context
	services.AddDbContextModule<CoreDbContextModule>();
	services.AddDbContextModule<RelationsDbContextModule>();
	services.AddDbContextModule<CurrencyDbContextModule>();
	services.AddDbContextModule<ProductDbContextModule>();
	services.AddDbContextModule<IdentityDbContextModule>();
	services.AddDbContextModule<PurchaseDbContextModule>();
	services.AddDbContextModule<SaleDbContextModule>();
	services.AddDbContextModule<AnalyticsDbContextModule>();
	services.AddDbContextModule<BalanceDbContextModule>();
	services.AddDbContextModule<LogisticsDbContextModule>();
	services.AddDbContextModule<CartDbContextModule>();
	services.AddDbContextModule<DocumentsDbContextModule>();
	services.AddDbContextModule<JobsDbContextModule>();
	services.AddDbContextModule<PlatformDbContextModule>();
	services.AddDbContextModule<MarketSourcesDbContextModule>();
	services.AddDbContextModule<NotificationsDbContextModule>();
	services.AddDbContextModule<OrderDbContextModule>();
	services.AddDbContextModule<HistoryDbContextModule>();
	services.AddDbContextModule<OrganizationDbContextModule>();
	services.AddDbContextModule<StorageDbContextModule>();
	services.AddDbContextModule<PricingDbContextModule>();
	services.AddDbContext<UnifiedDbContext>((sp, options) =>
	{
		var connectionString = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString;
		options.UseNpgsql(connectionString, x => x.MigrationsAssembly("Main.Migrator"));
	});

	//used for password hash etc
	services.AddSingleton(new Hasher());
	services.AddSingleton<IPasswordHasher>(sp => sp.GetRequiredService<Hasher>());
	services.AddSingleton<IValueHasher>(sp => sp.GetRequiredService<Hasher>());
	services.AddSingleton(new PasswordRules());
	services.AddSingleton<IPasswordManager, PasswordManager>();

	services
		.AddOptions<ServiceSecrets>()
		.BindConfiguration(ServiceSecrets.SectionName)
		.ValidateDataAnnotations()
		.ValidateOnStart();
});

builder.ConfigureServices((_, services) =>
{
	services.AddScoped<ISeed<UnifiedDbContext>, PermissionSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, RoleSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, RolePermissionSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, UserSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, SystemOrganizationSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, CurrencySeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, MarkupGroupSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, AdminSeed>();
	services.AddScoped<ISeed<UnifiedDbContext>, ScheduledLrtSeed>();
});

var host = builder.Build();

using var scope = host.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<UnifiedDbContext>();

await db.Database.MigrateAsync();

Console.WriteLine("Main migrations applied successfully");

if (!seedingRequested)
	return;

Console.WriteLine("Seeding database...");

await host.SeedAsync<UnifiedDbContext>();

Console.WriteLine("Database seeded successfully");
