namespace Main.Modules.Sale.Abstractions.Models;

public sealed record IssueSaleRequest(
	Guid BuyerUserId,
	Guid OrganizationId,
	int CurrencyId,
	string StorageCode,
	DateTime SaleDateTime,
	IReadOnlyCollection<NewSaleContentDto> Contents,
	string? Comment,
	decimal? PayedSum,
	bool ForcePayment);
