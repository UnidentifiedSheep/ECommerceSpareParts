namespace Contracts.Models.MarketSource;

public record ContractPriceInfoDto
{
	public required decimal Price { get; init; }

	public required string CurrencyCode { get; init; }
}
