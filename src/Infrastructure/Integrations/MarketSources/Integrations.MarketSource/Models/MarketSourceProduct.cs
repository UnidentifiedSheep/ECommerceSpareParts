namespace Integrations.MarketSource.Models;

public class MarketSourceProduct
{
	public required string Id { get; init; }

	public required string Number { get; init; }

	public required string Brand { get; init; }

	public required IReadOnlyList<string> Names { get; init; }

	public required IReadOnlyList<MarketSourceProduct> Analogues { get; init; } = [];

	public required IReadOnlyList<MarketSourcePosition> Positions { get; init; } = [];
}
