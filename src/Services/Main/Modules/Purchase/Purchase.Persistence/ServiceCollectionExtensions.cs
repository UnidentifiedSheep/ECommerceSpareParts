using Main.Modules.Product.Abstractions;
using Main.Modules.Purchase.Persistence.ProductMerging;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Purchase.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddPurchasePersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<PurchaseDbContextModule>()
			.AddEntities(typeof(Entities.Purchase.Purchase.Purchase).Assembly);
		services.AddScoped<IProductMergeParticipant, PurchaseProductMergeParticipant>();

		return services;
	}
}
