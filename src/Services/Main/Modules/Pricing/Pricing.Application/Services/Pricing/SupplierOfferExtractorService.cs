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

public class SupplierOfferExtractorService(
	ILogger<SupplierOfferExtractorService> logger,
	IDistributedLockProvider distributedLockProvider,
	IProductReferenceResolver referenceResolver,
	ISupplierOfferRequestMarkerService markerService,
	IMarketSourceClientFactory supplierFactory) : ISupplierOfferExtractorService
{
	public async Task<SupplierOfferExtractionResult[]> ExtractOffers(
		string storageCode,
		int productId,
		CancellationToken token = default)
	{
		var suppliers = await supplierFactory.GetAvailableClients(MarketSourceRoles.Supplier, token);
		if (suppliers.Count == 0)
			return [];

		var tasks = suppliers
			.Select(x => GetFromSupplier(
				x,
				productId,
				storageCode,
				token))
			.ToList();

		return await Task.WhenAll(tasks);
	}

	private async Task<SupplierOfferExtractionResult> GetFromSupplier(
		IMarketSourceClient supplier,
		int productId,
		string storageCode,
		CancellationToken token)
	{
		try
		{
			return await GetFromSupplierCore(
				supplier,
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
				"Supplier offer extraction failed. Supplier: {Supplier}, ProductId: {ProductId}, Storage: {StorageCode}",
				supplier.Source,
				productId,
				storageCode);
			await markerService.MarkAsFailedAsync(
				supplier.Source,
				productId,
				storageCode);
			return SupplierOfferExtractionResult.Failed(supplier.Source);
		}
	}

	private async Task<SupplierOfferExtractionResult> GetFromSupplierCore(
		IMarketSourceClient supplier,
		int productId,
		string storageCode,
		CancellationToken token)
	{
		if (await markerService.HasAnyMarkerAsync(
				supplier.Source,
				productId,
				storageCode,
				token))
			return SupplierOfferExtractionResult.SkippedByRefreshMarker(supplier.Source);

		var result = await distributedLockProvider.TryExecuteWithLock(
			CacheKeys.Offer.Lock.Key(
				supplier.Source,
				productId,
				storageCode),
			CacheKeys.Offer.Lock.Ttl,
			async ct =>
			{
				if (await markerService.HasAnyMarkerAsync(
						supplier.Source,
						productId,
						storageCode,
						ct))
					return SupplierOfferExtractionResult.SkippedByRefreshMarker(supplier.Source);

				var references = await referenceResolver.GetSupplierReferencesAsync(
					[productId],
					supplier.Source,
					ct);

				if (references.Count == 0)
				{
					await markerService.MarkAsFailedAsync(
						supplier.Source,
						productId,
						storageCode);
					return SupplierOfferExtractionResult.NoSupplierReference(supplier.Source);
				}

				var reference = references[0];

				var response = await supplier.GetProductsAsync(
					new GetProductsRequest
					{
						StorageCode = storageCode,
						Brand = reference.SupplierProducerName,
						Number = reference.Sku,
						ShowAnalogues = true
					},
					ct);

				if (!response.Success || response.Value == null)
				{
					await markerService.MarkAsFailedAsync(
						supplier.Source,
						productId,
						storageCode);
					return SupplierOfferExtractionResult.SupplierRequestFailed(supplier.Source);
				}

				await markerService.MarkAsOkAsync(
					supplier.Source,
					productId,
					storageCode,
					ct);

				return response.ValueOrThrow.Count switch
				{
					1 => SupplierOfferExtractionResult.Success(supplier.Source, response.ValueOrThrow[0]),
					0 => SupplierOfferExtractionResult.SupplierReturnedEmpty(supplier.Source),
					_ => SupplierOfferExtractionResult.InvalidSupplierResponse(supplier.Source)
				};
			},
			token);

		return result ?? SupplierOfferExtractionResult.AlreadyRefreshing(supplier.Source);
	}
}
