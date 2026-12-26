namespace Pricing.Entities.Enums;

public enum OfferExtractionStatus
{
	Success,

	SkippedByRefreshMarker,

	AlreadyRefreshing,

	NoReference,

	RequestFailed,

	ReturnedEmpty,

	InvalidResponse,

	Failed
}
