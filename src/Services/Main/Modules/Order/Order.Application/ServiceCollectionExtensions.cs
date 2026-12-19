using Application.Common.Extensions;
using Application.Common.Host;
using Main.Entities.Order.History;
using Main.Modules.Order.Application.Configs;
using Main.Modules.Order.Application.Services;
using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Main.Modules.Order.Application;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddOrderApplication(this IServiceCollection services)
	{
		OrderSortByConfig.Configure();

		services.AddModuleApplication(OrderApplicationAssembly.Value);
		services.AddScoped<IProductDeletionRule, OrderItemProductDeletionRule>();
		services.AddHistoryReasons(typeof(OrderHistoryReasons).Assembly);

		return services;
	}
}
