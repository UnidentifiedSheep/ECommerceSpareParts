using Domain.Interfaces.Events;
using MarketSources.Models;
using Pricing.Abstractions.Models;

namespace Pricing.Abstractions.Events;

public sealed record SupplierOffersRefreshedEvent(
	MarketSourceKey Supplier,
	string StorageCode,
	DateTime SeenAt,
	IReadOnlyList<SupplierOfferSnapshot> Offers) : IBatchableDomainEvent;
