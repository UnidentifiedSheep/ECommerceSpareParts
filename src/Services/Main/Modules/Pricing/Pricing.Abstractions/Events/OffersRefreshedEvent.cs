using Domain.Interfaces.Events;
using MarketSources.Models;
using Pricing.Abstractions.Models;

namespace Pricing.Abstractions.Events;

public sealed record OffersRefreshedEvent(
	MarketSourceKey Source,
	string? StorageCode,
	DateTime SeenAt,
	IReadOnlyList<OfferSnapshot> Offers) : IBatchableDomainEvent;
