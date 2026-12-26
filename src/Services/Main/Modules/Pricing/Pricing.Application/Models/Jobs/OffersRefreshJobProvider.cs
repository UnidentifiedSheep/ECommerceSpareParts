using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEntities.Job;
using Pricing.Application.Lrts.OffersRefresh;

namespace Pricing.Application.Models.Jobs;

[Lifetime(Lifetime.Singleton)]
public sealed class OffersRefreshJobProvider : IJobProvider<OffersRefreshLrt, OffersRefreshState>
{
	public Job Create(OffersRefreshState inputState, int maxAttempts = 3)
		=> SingleRunJob.CreateUnique(
			BuildNaturalKey(inputState.ProductId, inputState.StorageCode),
			OffersRefreshLrt.LrtName,
			JsonSerializer.Serialize(inputState),
			maxAttempts);

	private static string BuildNaturalKey(int productId, string? storageCode)
		=> $"{OffersRefreshLrt.LrtName}:{productId}:{storageCode}";
}
