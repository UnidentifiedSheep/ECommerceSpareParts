using Integrations.MarketSource.Models;
using MarketSources.Models;
using Pricing.Entities.Enums;

namespace Pricing.Application.Models;

public sealed record SupplierOfferExtractionResult
{
	public required MarketSourceKey Supplier { get; init; }

	public required MarketSourceProduct? Offer { get; init; }

	public SupplierOfferExtractionStatus Status { get; init; }

	public bool IsSuccess => Status == SupplierOfferExtractionStatus.Success;

	public static SupplierOfferExtractionResult SkippedByRefreshMarker(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.SkippedByRefreshMarker);

	public static SupplierOfferExtractionResult AlreadyRefreshing(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.AlreadyRefreshing);

	public static SupplierOfferExtractionResult NoSupplierReference(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.NoSupplierReference);

	public static SupplierOfferExtractionResult SupplierRequestFailed(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.SupplierRequestFailed);

	public static SupplierOfferExtractionResult Failed(MarketSourceKey supplier)
		=> EmptyCore(supplier, SupplierOfferExtractionStatus.Failed);

	public static SupplierOfferExtractionResult SupplierReturnedEmpty(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.SupplierReturnedEmpty);

	public static SupplierOfferExtractionResult InvalidSupplierResponse(MarketSourceKey supplier)
		=> EmptyCore(
			supplier,
			SupplierOfferExtractionStatus.InvalidSupplierResponse);

	public static SupplierOfferExtractionResult Success(MarketSourceKey supplier, MarketSourceProduct? offer)
		=> new()
		{
			Supplier = supplier,
			Offer = offer,
			Status = SupplierOfferExtractionStatus.Success
		};

	private static SupplierOfferExtractionResult EmptyCore(
		MarketSourceKey supplier,
		SupplierOfferExtractionStatus status)
		=> new()
		{
			Supplier = supplier,
			Status = status,
			Offer = null
		};
}
