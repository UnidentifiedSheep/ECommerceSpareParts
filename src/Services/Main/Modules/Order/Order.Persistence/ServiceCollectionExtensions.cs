using Main.Modules.Order.Application.Interfaces.Persistence;
using Main.Modules.Order.Persistence.Repositories;
using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using NamedObject;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Order.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOrderPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<OrderDbContextModule>()
			.AddEntities(typeof(Entities.Order.Order.Order).Assembly);
		services.RegisterNamedObject<IProductMergeParticipant>(typeof(OrderDbContextModule).Assembly);
		services.AddEntityHistoryConfigurations(typeof(OrderDbContextModule).Assembly);
		services.AddScoped<IOrderRepository, OrderRepository>();

		return services;
	}
}
