using EFCore.BulkExtensions;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repository;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Entities.Offers;
using Security.Core.Interfaces;
using IQueryableExtensions = Persistence.Interfaces.IQueryableExtensions;

namespace Pricing.Persistence.Repositories;

public class PriceOfferRepository(UnifiedDbContext context,
	IUserContext userContext,
	IQueryableExtensions extensions)
	: LinqRepositoryBase<UnifiedDbContext, PriceOffer, Guid>(context, extensions), IPriceOfferRepository
{
	public async Task UpsertOffersAsync(
		IEnumerable<PriceOffer> offers,
		CancellationToken cancellationToken = default)
	{
		var allOffers = offers.ToList();

		allOffers.ForEach(x => x.Touch(userContext.UserIdOrNull));

		await Context.BulkInsertOrUpdateAsync(
			allOffers,
			new BulkConfig
			{
				UpdateByProperties =
				[
					nameof(PriceOffer.ProductId),
					nameof(PriceOffer.Source),
					nameof(PriceOffer.SourceOfferKey),
					nameof(PriceOffer.OfferForStorage)
				],
				PropertiesToIncludeOnUpdate =
				[
					nameof(PriceOffer.CurrencyId),
					nameof(PriceOffer.SourceWarehouseName),
					nameof(PriceOffer.PurchasePrice),
					nameof(PriceOffer.AvailableQuantity),
					nameof(PriceOffer.MinimumPurchaseQuantity),
					nameof(PriceOffer.QuantityCoefficient),
					nameof(PriceOffer.DaysToRefund),
					nameof(PriceOffer.DeliveryDays),
					nameof(PriceOffer.GuaranteedDeliveryDays),
					nameof(PriceOffer.DeliveryProbability),
					nameof(PriceOffer.OrderTill),
					nameof(PriceOffer.ExpiresAt),
					nameof(PriceOffer.SourceOccurredAt),
					nameof(PriceOffer.UpdatedAt),
					nameof(PriceOffer.WhoUpdated)
				],
				OnConflictUpdateWhereSql = (existingTable, insertedTable) =>
					$"{insertedTable}.source_occurred_at IS NULL " +
					$"OR {existingTable}.source_occurred_at IS NULL " +
					$"OR {insertedTable}.source_occurred_at > {existingTable}.source_occurred_at"
			},
			cancellationToken: cancellationToken);
	}
	public Task DeleteOffersAsync(
		int productId,
		string? storageCode,
		IEnumerable<MarketSourceKey> sources,
		CancellationToken cancellationToken = default)
		=> Context
			.Set<PriceOffer>()
			.Where(x => x.ProductId == productId)
			.Where(x => x.OfferForStorage == storageCode)
			.Where(x => sources.Contains(x.Source))
			.ExecuteDeleteAsync(cancellationToken);

	public Task DeleteOurWarehouseOffersAsync(
		IEnumerable<string> sourceKeys,
		CancellationToken cancellationToken = default)
	{
		var keys = sourceKeys.ToList();
		return Context
			.Set<PriceOffer>()
			.Where(x => x.Source == OurWarehouseMarketSource.SourceKey)
			.Where(x => keys.Contains(x.SourceOfferKey))
			.ExecuteDeleteAsync(cancellationToken);
	}

	public Task DeleteEmptyOurWarehouseOffersAsync(CancellationToken cancellationToken = default)
		=> Context
			.Set<PriceOffer>()
			.Where(x => x.Source == OurWarehouseMarketSource.SourceKey)
			.Where(x => x.AvailableQuantity <= 0)
			.ExecuteDeleteAsync(cancellationToken);
}
