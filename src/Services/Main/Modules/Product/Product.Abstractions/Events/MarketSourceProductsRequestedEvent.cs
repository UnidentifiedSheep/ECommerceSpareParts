using Contracts.Models.MarketSource;
using MarketSources.Models;

namespace Main.Modules.Product.Abstractions.Events;

public record MarketSourceProductsRequestedEvent
{
	public required DateTime OccurredAt { get; init; }

	public required MarketSourceKey Source { get; init; }

	public required string? RequestedStorageCode { get; init; }

	public required IReadOnlyCollection<ContractMarketSourceProductDto> Products { get; init; }
}
