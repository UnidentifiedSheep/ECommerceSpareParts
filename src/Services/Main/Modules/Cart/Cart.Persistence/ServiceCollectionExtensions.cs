using Main.Modules.Cart.Persistence.ProductMerging;
using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Cart.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddCartPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<CartDbContextModule>()
			.AddEntities(typeof(Entities.Cart.Cart.Cart).Assembly);
		services.AddScoped<IProductMergeParticipant, CartProductMergeParticipant>();

		return services;
	}
}
