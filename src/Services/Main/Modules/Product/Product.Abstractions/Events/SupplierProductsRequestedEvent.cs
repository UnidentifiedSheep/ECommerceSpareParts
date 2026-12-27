using Contracts.Models.Supplier;
using MarketSources.Models;

namespace Main.Modules.Product.Abstractions.Events;

public record SupplierProductsRequestedEvent
{
	public required DateTime OccurredAt { get; init; }

	public required MarketSourceKey Supplier { get; init; }

	public required string RequestedStorageCode { get; init; }

	public required IReadOnlyCollection<ContractSupplierProductDto> Products { get; init; }
}
