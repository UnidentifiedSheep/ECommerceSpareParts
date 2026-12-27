namespace Contracts.Models.MarketSource;

public class ContractMarketSourceProductDto
{
	public required string Id { get; init; }

	public required string Number { get; init; }

	public required string Brand { get; init; }

	public required IReadOnlyList<string> Names { get; init; }

	public required IReadOnlyList<ContractMarketSourceProductDto> Analogues { get; init; } = [];

	public required IReadOnlyList<ContractMarketSourcePositionDto> Positions { get; init; } = [];
}
