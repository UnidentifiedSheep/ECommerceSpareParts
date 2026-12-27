using Application.Common.Interfaces.Cache;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Models.Requests;
using Main.Modules.Product.Abstractions;
using MarketSources.Enums;
using MarketSources.Models;
using Microsoft.Extensions.Logging;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Application.Static;

namespace Pricing.Application.Services.Pricing;

public class OfferExtractorService(
	ILogger<OfferExtractorService> logger,
	IDistributedLockProvider distributedLockProvider,
	IProductReferenceResolver referenceResolver,
	IOfferRequestMarkerService markerService,
	IMarketSourceClientFactory clientFactory) : IOfferExtractorService
{
	public async Task<bool> NeedsRefresh(
		MarketSourceRoles roles,
		string? storageCode,
		int productId,
		CancellationToken token = default)
	{
		var clients = await clientFactory.GetAvailableClients(roles, token);

		var marked = await GetMarkedSourcesAsync(
			clients,
			productId,
			storageCode,
			token);

		return clients.Any(x => !marked.Contains(x.Source));
	}

	public async Task<OfferExtractionResult[]> ExtractOffers(
		MarketSourceRoles roles,
		string? storageCode,
		int productId,
		CancellationToken token = default)
	{
		var clients = await clientFactory.GetAvailableClients(roles, token);
		if (clients.Count == 0)
			return [];

		var marked = await GetMarkedSourcesAsync(
			clients,
			productId,
			storageCode,
			token);
		var references = await GetReferencesAsync(
			clients.Select(x => x.Source).Where(x => !marked.Contains(x)).ToList(),
			productId,
			token);

		return await Task.WhenAll(
			clients.Select(x => marked.Contains(x.Source)
				? Task.FromResult(OfferExtractionResult.SkippedByRefreshMarker(x.Source))
				: GetFromClient(
					x,
					references.GetValueOrDefault(x.Source),
					productId,
					storageCode,
					token)));
	}

	private Task<IReadOnlySet<MarketSourceKey>> GetMarkedSourcesAsync(
		IReadOnlyCollection<IMarketSourceClient> clients,
		int productId,
		string? storageCode,
		CancellationToken token)
		=> markerService.GetMarkedSourcesAsync(
			clients.Select(x => x.Source).ToList(),
			productId,
			storageCode,
			token);

	private async Task<Dictionary<MarketSourceKey, MarketSourceProductReference>> GetReferencesAsync(
		IReadOnlyCollection<MarketSourceKey> sources,
		int productId,
		CancellationToken token)
		=> sources.Count == 0
			? []
			: (await referenceResolver.GetMarketSourceReferencesAsync([productId], sources, token))
			.ToDictionary(x => x.Source);

	private async Task<OfferExtractionResult> GetFromClient(
		IMarketSourceClient client,
		MarketSourceProductReference? reference,
		int productId,
		string? storageCode,
		CancellationToken token)
	{
		try
		{
			return await GetFromClientCore(
				client,
				reference,
				productId,
				storageCode,
				token);
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			logger.LogError(
				ex,
				"Offer extraction failed. Source: {Source}, ProductId: {ProductId}, Storage: {StorageCode}",
				client.Source,
				productId,
				storageCode);
			await markerService.MarkAsFailedAsync(
				client.Source,
				productId,
				storageCode);
			return OfferExtractionResult.Failed(client.Source);
		}
	}

	private async Task<OfferExtractionResult> GetFromClientCore(
		IMarketSourceClient client,
		MarketSourceProductReference? reference,
		int productId,
		string? storageCode,
		CancellationToken token)
	{
		var result = await distributedLockProvider.TryExecuteWithLock(
			CacheKeys.Offer.Lock.Key(
				client.Source,
				productId,
				storageCode),
			CacheKeys.Offer.Lock.Ttl,
			async ct =>
			{
				if (await markerService.HasAnyMarkerAsync(
						client.Source,
						productId,
						storageCode,
						ct))
					return OfferExtractionResult.SkippedByRefreshMarker(client.Source);

				if (reference is null)
				{
					await markerService.MarkAsFailedAsync(
						client.Source,
						productId,
						storageCode);
					return OfferExtractionResult.NoReference(client.Source);
				}

				var response = await client.GetProductsAsync(
					new GetProductsRequest
					{
						StorageCode = storageCode,
						Brand = reference.SourceProducerName,
						Number = reference.Sku,
						ShowAnalogues = true
					},
					ct);

				if (!response.Success || response.Value == null)
				{
					await markerService.MarkAsFailedAsync(
						client.Source,
						productId,
						storageCode);
					return OfferExtractionResult.RequestFailed(client.Source);
				}

				if (!reference.IsMapped && response.Value.All(x => x.Positions.Count == 0))
					logger.LogWarning(
						"Source returned no offers for a producer without mapping. " +
						"Source: {Source}, ProductId: {ProductId}, Producer: {ProducerName}, Sku: {Sku}",
						client.Source,
						productId,
						reference.SourceProducerName,
						reference.Sku);

				await markerService.MarkAsOkAsync(
					client.Source,
					productId,
					storageCode,
					ct);

				return response.ValueOrThrow.Count switch
				{
					1 => OfferExtractionResult.Success(client.Source, response.ValueOrThrow[0]),
					0 => OfferExtractionResult.ReturnedEmpty(client.Source),
					_ => OfferExtractionResult.InvalidResponse(client.Source)
				};
			},
			token);

		return result ?? OfferExtractionResult.AlreadyRefreshing(client.Source);
	}
}
