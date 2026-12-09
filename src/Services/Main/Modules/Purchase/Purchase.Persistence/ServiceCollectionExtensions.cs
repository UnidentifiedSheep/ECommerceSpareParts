using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using NamedObject;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Purchase.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddPurchasePersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<PurchaseDbContextModule>()
			.AddEntities(typeof(Entities.Purchase.Purchase.Purchase).Assembly);
		services.RegisterNamedObject<IProductMergeParticipant>(typeof(PurchaseDbContextModule).Assembly);

		return services;
	}
}
