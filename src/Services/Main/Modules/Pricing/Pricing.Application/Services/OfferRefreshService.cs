using Application.Common.Extensions;
using Application.Common.Interfaces.Events;
using Integrations.MarketSource.Models;
using Main.Modules.Product.Abstractions.Events;
using MarketSources.Models;
using Microsoft.Extensions.Logging;
using Pricing.Abstractions.Events;
using Pricing.Abstractions.Models;
using Pricing.Application.Events;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Entities.Enums;
using Pricing.Entities.Offers;

namespace Pricing.Application.Services;

public class OfferRefreshService(
	ISupplierOfferConverterService converterService,
	ICompetitorOfferConverterService competitorConverterService,
	IPriceOfferRepository offerRepository,
	IIntegrationEventScope integrationEventScope,
	IPriceOfferRefreshStateRepository stateRepository,
	IOfferRequestMarkerService markerService,
	IDomainEventScope domainEventScope,
	ILogger<OfferRefreshService> logger) : IOfferRefreshService
{
	public async Task<IReadOnlyList<PriceOffer>> ApplyExtractedOffersAsync(
		DateTime extractedAt,
		int productId,
		string storageCode,
		IReadOnlyList<OfferExtractionResult> extracted,
		CancellationToken token = default)
	{
		var successful = extracted.Where(x => x is { IsSuccess: true, Offer: not null }).ToList();

		var supplierPositions = successful
			.GroupBy(x => x.Source)
			.ToDictionary(
				x => x.Key,
				IReadOnlyList<MarketSourcePosition> (x) => x.SelectMany(r => r.Offer!.Positions).ToList());

		var offers = await RefreshOffersAsync(
			extractedAt,
			productId,
			storageCode,
			supplierPositions,
			token);

		PublishProductsRequested(extractedAt, storageCode, successful);

		return offers;
	}

	public async Task<IReadOnlyList<PriceOffer>> ApplyCompetitorOffersAsync(
		DateTime extractedAt,
		int productId,
		IReadOnlyList<OfferExtractionResult> extracted,
		CancellationToken token = default)
	{
		var offers = new List<PriceOffer>();

		foreach (var result in extracted.Where(x => x.IsSuccess || x.Status == OfferExtractionStatus.ReturnedEmpty))
			offers.AddRange(
				await RefreshCompetitorOffersAsync(
					extractedAt,
					result.Source,
					new Dictionary<int, IReadOnlyList<MarketSourcePosition>>
					{
						[productId] = result.Offer?.Positions ?? []
					},
					token));

		PublishProductsRequested(
			extractedAt,
			null,
			extracted.Where(x => x is { IsSuccess: true, Offer: not null }));

		return offers;
	}

	public async Task<IReadOnlyList<PriceOffer>> RefreshCompetitorOffersAsync(
		DateTime extractedAt,
		MarketSourceKey source,
		IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>> positions,
		CancellationToken token = default)
	{
		if (positions.Count == 0)
			return [];

		var allowed = await UpsertStatesAsync(
			extractedAt,
			null,
			positions.Select(x => (x.Key, source, x.Value.Count)),
			token);

		var refreshed = positions.Keys
			.Where(x => allowed.Contains(new PriceOfferRefreshStateKey(x, source, null)))
			.ToList();

		if (refreshed.Count == 0)
			return [];

		var offers = new List<PriceOffer>();
		var notFoundCurrencies = new HashSet<string>();

		foreach (var productId in refreshed)
		{
			var result = await competitorConverterService.ConvertAsync(
				productId,
				source,
				positions[productId],
				token);

			offers.AddRange(result.Offers);
			notFoundCurrencies.UnionWith(result.NotFoundCurrencies);

			await offerRepository.DeleteOffersAsync(
				productId,
				null,
				[source],
				token);
		}

		LogNotFoundCurrencies(notFoundCurrencies);

		if (offers.Count != 0)
			await offerRepository.UpsertOffersAsync(offers, token);

		PublishRefreshed(
			null,
			source,
			offers,
			extractedAt);

		await markerService.MarkAsOkAsync(
			refreshed,
			source,
			null,
			token);

		return offers;
	}

	public Task<IReadOnlyList<PriceOffer>> RefreshOffersAsync(
		int productId,
		string storageCode,
		IReadOnlyDictionary<MarketSourceKey, IReadOnlyList<MarketSourcePosition>> supplierPositions,
		CancellationToken token = default)
		=> RefreshOffersAsync(
			DateTime.UtcNow,
			productId,
			storageCode,
			supplierPositions,
			token);

	public async Task<IReadOnlyList<PriceOffer>> RefreshOffersAsync(
		DateTime dataExtractionTime,
		string storageCode,
		MarketSourceKey supplier,
		IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>> supplierPositions,
		CancellationToken token = default)
	{
		if (supplierPositions.Count == 0)
			return [];

		var events = new List<ProductPriceOffersUpdatedEvent>();
		var offers = new List<PriceOffer>();
		var notFoundCurrencies = new HashSet<string>();
		var refreshed = new HashSet<int>();

		var allowed = await UpsertStatesAsync(
			dataExtractionTime,
			storageCode,
			supplierPositions.Select(x => (x.Key, supplier, x.Value.Count)),
			token);

		foreach (var (productId, positions) in supplierPositions)
		{
			if (!allowed.Contains(new PriceOfferRefreshStateKey(productId, supplier, storageCode)))
				continue;

			refreshed.Add(productId);
			events.Add(
				new ProductPriceOffersUpdatedEvent
				{
					ProductId = productId, StorageCode = storageCode
				});

			var result = await converterService.ConvertAsync(
				productId,
				storageCode,
				new Dictionary<MarketSourceKey, IReadOnlyList<MarketSourcePosition>>
				{
					[supplier] = positions
				},
				token);

			foreach (var supplierOffer in result)
			{
				offers.AddRange(supplierOffer.Offers);
				notFoundCurrencies.UnionWith(supplierOffer.NotFoundCurrencies);
			}

			await offerRepository.DeleteOffersAsync(
				productId,
				storageCode,
				[supplier],
				token);
		}

		LogNotFoundCurrencies(notFoundCurrencies);

		if (offers.Count != 0)
			await offerRepository.UpsertOffersAsync(offers, token);

		PublishRefreshed(
			storageCode,
			supplier,
			offers,
			dataExtractionTime);

		await markerService.MarkAsOkAsync(
			refreshed,
			supplier,
			storageCode,
			token);

		integrationEventScope.AddRange(events);

		return offers;
	}

	private async Task<IReadOnlyList<PriceOffer>> RefreshOffersAsync(
		DateTime dataExtractionTime,
		int productId,
		string storageCode,
		IReadOnlyDictionary<MarketSourceKey, IReadOnlyList<MarketSourcePosition>> supplierPositions,
		CancellationToken token = default)
	{
		if (supplierPositions.Count == 0)
			return [];

		var result = await converterService.ConvertAsync(
			productId,
			storageCode,
			supplierPositions,
			token);

		var offers = new List<PriceOffer>();
		var notFoundCurrencies = new HashSet<string>();

		foreach (var supplierOffer in result)
		{
			offers.AddRange(supplierOffer.Offers);
			notFoundCurrencies.UnionWith(supplierOffer.NotFoundCurrencies);
		}

		LogNotFoundCurrencies(notFoundCurrencies);

		var allowed = await UpsertStatesAsync(
			dataExtractionTime,
			storageCode,
			supplierPositions.Select(x => (productId, x.Key, x.Value.Count)),
			token);

		var refreshedSuppliers = supplierPositions.Keys
			.Where(x => allowed.Contains(new PriceOfferRefreshStateKey(productId, x, storageCode)))
			.ToList();

		if (refreshedSuppliers.Count == 0)
			return [];

		await offerRepository.DeleteOffersAsync(
			productId,
			storageCode,
			refreshedSuppliers,
			token);

		foreach (var supplier in refreshedSuppliers)
			PublishRefreshed(
				storageCode,
				supplier,
				offers,
				dataExtractionTime);

		if (offers.Count == 0)
			return [];

		var allowedSources = refreshedSuppliers.ToHashSet();

		var filteredOffers = offers.Where(x => allowedSources.Contains(x.Source)).ToList();

		if (filteredOffers.Count == 0)
			return filteredOffers;

		integrationEventScope.Add(
			new ProductPriceOffersUpdatedEvent
			{
				StorageCode = storageCode, ProductId = productId
			});
		await offerRepository.UpsertOffersAsync(filteredOffers, token);

		return filteredOffers;
	}

	private async Task<IReadOnlySet<PriceOfferRefreshStateKey>> UpsertStatesAsync(
		DateTime dataExtractionTime,
		string? storageCode,
		IEnumerable<(int ProductId, MarketSourceKey Source, int OffersCount)> items,
		CancellationToken token)
	{
		var states = items
			.Select(x =>
			{
				var state = PriceOfferRefreshState.Create(
					x.ProductId,
					x.Source,
					storageCode);

				state.OffersUpdated(dataExtractionTime, x.OffersCount);

				return state;
			})
			.ToList();

		return await stateRepository.UpsertStatesAsync(states, token);
	}

	private void PublishProductsRequested(
		DateTime extractedAt,
		string? storageCode,
		IEnumerable<OfferExtractionResult> successful)
		=> integrationEventScope.AddRange(
			successful
				.Select(x => new MarketSourceProductsRequestedEvent
				{
					Source = x.Source,
					OccurredAt = extractedAt,
					RequestedStorageCode = storageCode,
					Products = [x.Offer!.ToContract()]
				})
				.ToList());

	private void PublishRefreshed(
		string? storageCode,
		MarketSourceKey source,
		IReadOnlyCollection<PriceOffer> offers,
		DateTime seenAt)
	{
		var snapshots = offers
			.Where(x => x.Source == source && x.OfferForStorage == storageCode)
			.Select(x => new OfferSnapshot(
				x.ProductId,
				x.CurrencyId,
				x.PurchasePrice,
				x.DeliveryDays ?? 0,
				x.GuaranteedDeliveryDays,
				x.DeliveryProbability))
			.ToList();

		if (snapshots.Count == 0)
			return;

		domainEventScope.Add(
			new OffersRefreshedEvent(
				source,
				storageCode,
				seenAt,
				snapshots));
	}

	private void LogNotFoundCurrencies(HashSet<string> notFoundCurrencies)
	{
		if (notFoundCurrencies.Count == 0)
			return;

		logger.LogWarning(
			"Unable to find currency for {CurrencyCode}. When tried to get price offers from market source.",
			string.Join(", ", notFoundCurrencies));
	}
}
