using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using NamedObject;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Cart.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddCartPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<CartDbContextModule>()
			.AddEntities(typeof(Entities.Cart.Cart.Cart).Assembly);
		services.RegisterNamedObject<IProductMergeParticipant>(typeof(CartDbContextModule).Assembly);

		return services;
	}
}
