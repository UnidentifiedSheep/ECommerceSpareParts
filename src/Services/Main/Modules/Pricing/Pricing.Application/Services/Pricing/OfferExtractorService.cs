using Application.Common.Interfaces.Cache;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Models.Requests;
using Main.Modules.Product.Abstractions;
using MarketSources.Enums;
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

		foreach (var client in clients)
			if (!await markerService.HasAnyMarkerAsync(
					client.Source,
					productId,
					storageCode,
					token))
				return true;

		return false;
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

		var tasks = clients
			.Select(x => GetFromClient(
				x,
				productId,
				storageCode,
				token))
			.ToList();

		return await Task.WhenAll(tasks);
	}

	private async Task<OfferExtractionResult> GetFromClient(
		IMarketSourceClient client,
		int productId,
		string? storageCode,
		CancellationToken token)
	{
		try
		{
			return await GetFromClientCore(
				client,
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
		int productId,
		string? storageCode,
		CancellationToken token)
	{
		if (await markerService.HasAnyMarkerAsync(
				client.Source,
				productId,
				storageCode,
				token))
			return OfferExtractionResult.SkippedByRefreshMarker(client.Source);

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

				var references = await referenceResolver.GetSupplierReferencesAsync(
					[productId],
					client.Source,
					ct);

				if (references.Count == 0)
				{
					await markerService.MarkAsFailedAsync(
						client.Source,
						productId,
						storageCode);
					return OfferExtractionResult.NoReference(client.Source);
				}

				var reference = references[0];

				var response = await client.GetProductsAsync(
					new GetProductsRequest
					{
						StorageCode = storageCode,
						Brand = reference.SupplierProducerName,
						Number = reference.Sku,
						ShowAnalogues = storageCode is not null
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
						reference.SupplierProducerName,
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
