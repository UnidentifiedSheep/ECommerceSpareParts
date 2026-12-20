using GreenDonut;
using Main.Modules.Sale.Application.Dtos.Sale;
using Main.Modules.Sale.Application.Queries.Sales;
using MediatR;

namespace Main.Api.GraphQl.DataLoaders;

public static class SaleDataLoaders
{
	[DataLoader]
	public static async Task<IReadOnlyDictionary<Guid, SaleDto>> GetSaleByIdAsync(
		IReadOnlyList<Guid> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetSalesByIdsQuery(keys), cancellationToken)).Sales;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<Guid, SaleDto>> GetSaleByTransactionIdAsync(
		IReadOnlyList<Guid> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetSalesByTransactionIdsQuery(keys), cancellationToken)).Sales;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, SaleContentDto>> GetSaleContentByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetSaleContentsByContentIdsQuery(keys), cancellationToken)).Contents;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<SaleContentDto>>>
		GetSaleContentsByIdAsync(
			IReadOnlyList<Guid> keys,
			ISender sender,
			CancellationToken cancellationToken)
		=> (await sender.Send(new GetSalesContentsByIdsQuery(keys), cancellationToken)).Contents;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, IReadOnlyList<SaleContentDetailDto>>>
		GetSaleContentDetailsByIdAsync(
			IReadOnlyList<int> keys,
			ISender sender,
			CancellationToken cancellationToken)
		=> (await sender.Send(new GetSaleContentDetailsByIdsQuery(keys), cancellationToken)).Details;
}
