using Integrations.MarketSource.Models;
using MarketSources.Models;
using Pricing.Entities.Enums;

namespace Pricing.Application.Models;

public sealed record OfferExtractionResult
{
	public required MarketSourceKey Source { get; init; }

	public required MarketSourceProduct? Offer { get; init; }

	public OfferExtractionStatus Status { get; init; }

	public bool IsSuccess => Status == OfferExtractionStatus.Success;

	public static OfferExtractionResult SkippedByRefreshMarker(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.SkippedByRefreshMarker);

	public static OfferExtractionResult AlreadyRefreshing(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.AlreadyRefreshing);

	public static OfferExtractionResult NoReference(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.NoReference);

	public static OfferExtractionResult RequestFailed(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.RequestFailed);

	public static OfferExtractionResult Failed(MarketSourceKey source)
		=> EmptyCore(source, OfferExtractionStatus.Failed);

	public static OfferExtractionResult ReturnedEmpty(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.ReturnedEmpty);

	public static OfferExtractionResult InvalidResponse(MarketSourceKey source)
		=> EmptyCore(
			source,
			OfferExtractionStatus.InvalidResponse);

	public static OfferExtractionResult Success(MarketSourceKey source, MarketSourceProduct? offer)
		=> new()
		{
			Source = source,
			Offer = offer,
			Status = OfferExtractionStatus.Success
		};

	private static OfferExtractionResult EmptyCore(
		MarketSourceKey source,
		OfferExtractionStatus status)
		=> new()
		{
			Source = source,
			Status = status,
			Offer = null
		};
}
