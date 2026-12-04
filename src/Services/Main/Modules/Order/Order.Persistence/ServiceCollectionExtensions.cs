using Main.Modules.Order.Persistence.ProductMerging;
using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Order.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOrderPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<OrderDbContextModule>()
			.AddEntities(typeof(Entities.Order.Order.Order).Assembly);
		services.AddScoped<IProductMergeParticipant, OrderProductMergeParticipant>();

		return services;
	}
}
