using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEntities.Job;
using Main.Modules.Product.Application.Lrts.ProductImageStorageSync;

namespace Main.Modules.Product.Application.JobProviders;

[Lifetime(Lifetime.Singleton)]
public class ProductImageStorageSyncJobProvider
	: IJobProvider<ProductImageStorageSyncLrt, ProductImageStorageSyncInputState>
{
	public Job Create(ProductImageStorageSyncInputState inputState, int maxAttempts = 3)
	{
		inputState.ValidateState();
		return SingleRunJob.CreateUnique(
			"sync:product:images:storage",
			ProductImageStorageSyncLrt.Name,
			JsonSerializer.Serialize(inputState),
			maxAttempts);
	}
}
