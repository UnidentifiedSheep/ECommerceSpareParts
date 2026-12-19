using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEntities.Job;
using Main.Modules.Product.Application.Lrts.ProductMerge;

namespace Main.Modules.Product.Application.JobProviders;

[Lifetime(Lifetime.Singleton)]
public class ProductMergeJobProvider : IJobProvider<ProductMergeLrt, ProductMergeInputState>
{
	public Job Create(ProductMergeInputState inputState, int maxAttempts = 3)
	{
		inputState.ValidateState();
		var min = Math.Min(inputState.SourceId, inputState.TargetId);
		var max = Math.Max(inputState.SourceId, inputState.TargetId);

		return SingleRunJob.CreateUnique(
			$"product-merge:{min}:{max}",
			ProductMergeLrt.Name,
			JsonSerializer.Serialize(inputState),
			maxAttempts);
	}
}
