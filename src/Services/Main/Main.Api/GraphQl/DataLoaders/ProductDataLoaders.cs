using GreenDonut;
using Main.Modules.Product.Abstractions.Dtos.Product;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Queries.Characteristics;
using Main.Modules.Product.Application.Queries.Products;
using Main.Modules.Product.Application.Queries.Products.GetProductsEans;
using Main.Modules.Storage.Application.Dtos.Storage;
using Main.Modules.Storage.Application.Queries.Products;
using Main.Modules.Storage.Application.Queries.StorageContents.GetProductStorageContents;
using MediatR;

namespace Main.Api.GraphQl.DataLoaders;

public static class ProductDataLoaders
{
	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, long>> GetProductStockByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsStockByIdsQuery(keys), cancellationToken)).Stocks;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, CharacteristicDto>> GetCharacteristicByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetCharacteristicsByIdsQuery(keys), cancellationToken)).Characteristics;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, IReadOnlyList<string>>> GetProductEansByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsEansQuery(keys), cancellationToken)).Eans;

	[DataLoader]
	public static async Task<IReadOnlyDictionary<int, ProductGroupDto>> GetProductGroupByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductGroupsByIdsQuery(keys), cancellationToken)).Groups;

	[DataLoader]
	public static async Task<Dictionary<int, ProductDto>> GetProductByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductByIdsQuery(keys), cancellationToken)).Products.ToDictionary(
			x => x.Id,
			x => x);

	[DataLoader]
	public static async Task<Dictionary<int, ProductDto>> GetProductPairByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsPairsQuery(keys), cancellationToken)).Pairs.ToDictionary(
			x => x.Key,
			x => x.Value);

	[DataLoader]
	public static async Task<Dictionary<int, ProductSizeDto>> GetProductSizeByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsSizesByIdsQuery(keys), cancellationToken)).Sizes
			.ToDictionary(x => x.ProductId, x => x);

	[DataLoader]
	public static async Task<Dictionary<int, ProductWeightDto>> GetProductWeightByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsWeightsByIdsQuery(keys), cancellationToken)).Weights
			.ToDictionary(x => x.ProductId, x => x);

	[DataLoader]
	public static async Task<Dictionary<int, List<ProductCharacteristicDto>>>
		GetProductCharacteristicsByIdAsync(
			IReadOnlyList<int> keys,
			ISender sender,
			CancellationToken cancellationToken)
		=> (await sender.Send(new GetCharacteristicsBatchQuery(keys), cancellationToken)).Characteristics;

	[DataLoader]
	public static async Task<Dictionary<int, List<ProductLinkDto>>> GetProductContentsByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsContentsQuery(keys), cancellationToken)).Contents;

	[DataLoader]
	public static async Task<Dictionary<int, List<ProductLinkDto>>> GetProductParentsByIdAsync(
		IReadOnlyList<int> keys,
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductsParentsQuery(keys), cancellationToken)).Parents;

	[DataLoader]
	public static async Task<Dictionary<GetProductStorageContentsItem, IReadOnlyList<StorageContentDto>>>
		GetProductStorageContentsAsync(
			IReadOnlyList<GetProductStorageContentsItem> keys,
			ISender sender,
			CancellationToken cancellationToken)
		=> (await sender.Send(new GetProductStorageContentsQuery(keys), cancellationToken)).Content
			.ToDictionary(x => x.Key, x => x.Value);

	[DataLoader]
	public static async Task<Dictionary<GetAvailableProductsStockItem, int>> GetProductAvailableStockAsync(
		IReadOnlyList<GetAvailableProductsStockItem> keys,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(new GetAvailableProductsStockQuery(keys), cancellationToken);
		return result.Stocks;
	}
}
