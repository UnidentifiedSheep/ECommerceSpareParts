using Main.Entities.Storage.Storage;
using Main.Modules.Product.Abstractions;
using Main.Modules.Storage.Persistence.ProductMerging;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Common;
using Persistence.Extensions;

namespace Main.Modules.Storage.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddStoragePersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<StorageDbContextModule>().AddEntities(typeof(StorageContent).Assembly);
		services.AddScoped<IProductMergeParticipant, StorageProductMergeParticipant>();

		return services;
	}
}
