using System.Text.Json;
using Enums;
using GraphQL.Common.Attributes;
using GraphQL.Common.Extensions;
using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Inputs.Product;
using Main.Api.GraphQl.Types.Producer;
using Main.Entities.Product.Exceptions;
using Main.Modules.Analytics.Application.Charts.CoPurchaseRelated;
using Main.Modules.Analytics.Application.Queries;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Queries.Products;
using Main.Modules.Product.Application.Queries.Products.GetProductCrosses;
using Main.Modules.Sale.Application.Queries.Sales.GetProductSaleHistory;
using Main.Modules.Storage.Application.Queries.Products;
using Main.Modules.Storage.Application.Queries.StorageContents.GetProductStorageContents;
using MediatR;

namespace Main.Api.GraphQl.Types.Product;

[GraphQLName("Product")]
public record GqlProduct
{
	private readonly ProductDto? _product;

	public GqlProduct(int id) => Id = id;

	public GqlProduct(ProductDto product) : this(product.Id) => _product = product;

	[GraphQLName("id")]
	[Shareable]
	public int Id { get; }

	[GraphQLName("sku")]
	public async Task<string> GetSkuAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).Sku;

	[GraphQLName("name")]
	public async Task<string> GetNameAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).Name;

	[GraphQLName("description")]
	public async Task<string?> GetDescriptionAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).Description;

	[GraphQLName("indicator")]
	public async Task<string?> GetIndicatorAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).Indicator;

	[GraphQLName("images")]
	public async Task<List<string>> GetImagesAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).Images;

	[GraphQLName("eans")]
	[RequireAllPermissions(PermissionCodes.ARTICLE_EANS_GET)]
	public async Task<IReadOnlyList<string>> GetEansAsync(
		IProductEansByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(Id, cancellationToken) ?? [];

	[GraphQLName("rowVersion")]
	public async Task<uint> GetRowVersionAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetProductAsync(loader, cancellationToken)).RowVersion;

	[GraphQLName("producer")]
	public async Task<GqlProducer> GetProducerAsync(
		IProductByIdDataLoader productLoader,
		CancellationToken cancellationToken)
	{
		var product = await GetProductAsync(productLoader, cancellationToken);
		return new GqlProducer(product.ProducerId);
	}

	[GraphQLName("group")]
	public async Task<GqlProductGroup?> GetGroupAsync(
		IProductByIdDataLoader productLoader,
		CancellationToken cancellationToken)
	{
		var product = await GetProductAsync(productLoader, cancellationToken);
		return product.GroupId == null ? null : new GqlProductGroup(product.GroupId.Value);
	}

	[GraphQLName("size")]
	public async Task<GqlProductSize?> GetSizeAsync(
		IProductSizeByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var size = await loader.LoadAsync(Id, cancellationToken);
		return size is null ? null : new GqlProductSize(size);
	}

	[GraphQLName("weight")]
	public async Task<GqlProductWeight?> GetWeightAsync(
		IProductWeightByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var weight = await loader.LoadAsync(Id, cancellationToken);
		return weight is null ? null : new GqlProductWeight(weight);
	}

	[GraphQLName("pair")]
	public async Task<GqlProduct?> GetPairAsync(
		IProductPairByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var pair = await loader.LoadAsync(Id, cancellationToken);
		return pair is null ? null : new GqlProduct(pair);
	}

	[GraphQLName("contents")]
	public async Task<IReadOnlyList<GqlProductLink>> GetContentsAsync(
		IProductContentsByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var contents = await loader.LoadAsync(Id, cancellationToken);
		return contents?.Select(x => new GqlProductLink(x)).ToArray() ?? [];
	}

	[GraphQLName("parents")]
	public async Task<IReadOnlyList<GqlProductLink>> GetParentsAsync(
		IProductParentsByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var parents = await loader.LoadAsync(Id, cancellationToken);
		return parents?.Select(x => new GqlProductLink(x)).ToArray() ?? [];
	}

	[GraphQLName("donors")]
	public async Task<IReadOnlyList<GqlProductDonorLink>> GetDonorsAsync(
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(new GetProductDonorsQuery(Id), cancellationToken);
		return result.Donors.Select(x => new GqlProductDonorLink(x)).ToArray();
	}

	[GraphQLName("characteristics")]
	public async Task<IReadOnlyList<GqlProductCharacteristic>> GetCharacteristicsAsync(
		IProductCharacteristicsByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var characteristics = await loader.LoadAsync(Id, cancellationToken);
		return characteristics?.Select(x => new GqlProductCharacteristic(x)).ToArray() ?? [];
	}

	[GraphQLName("crosses")]
	public async Task<IReadOnlyList<GqlProduct>> GetCrossesAsync(
		GqlProductCrossesInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetProductCrossesQuery(
				Id,
				input.Pagination,
				input.SortBy.ToSortExpressions(),
				input.SearchTerm),
			cancellationToken);
		return result.Crosses.Select(product => new GqlProduct(product)).ToArray();
	}

	[GraphQLName("alsoBought")]
	public async Task<IReadOnlyList<GqlProduct>> GetAlsoBoughtAsync(
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new QueryChartDataSourceQuery(
				CoPurchaseRelatedChartDataSource.DataSourceSystemName,
				JsonSerializer.Serialize(
					new CoPurchaseRelatedChartQuery { ProductId = Id },
					JsonSerializerOptions.Web)),
			cancellationToken);

		return result.DataPoints
			.Cast<CoPurchaseRelatedDataPoint>()
			.Select(point => new GqlProduct(point.ProductId))
			.ToArray();
	}

	[GraphQLName("storageContents")]
	[RequireAnyPermission(PermissionCodes.STORAGES_CONTENT_GET_ALL)]
	public async Task<IReadOnlyList<GqlStorageContent>> GetStorageContentsAsync(
		GqlProductStorageContentsInput input,
		IProductStorageContentsDataLoader loader,
		CancellationToken cancellationToken)
	{
		var item = new GetProductStorageContentsItem(
			Id,
			input.Pagination,
			input.StorageCode,
			input.ShowZeroCount);

		var content = await loader.LoadAsync(item, cancellationToken);
		return content?.Select(x => new GqlStorageContent(x)).ToArray() ?? [];
	}

	[GraphQLName("stock")]
	public async Task<long> GetStockAsync(
		IProductStockByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(Id, cancellationToken);


	[GraphQLName("availableStock")]
	public async Task<int> GetAvailableStockAsync(
		IProductAvailableStockDataLoader loader,
		GqlProductAvailableStocksInput input,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(
			new GetAvailableProductsStockItem(Id, input.StorageCode),
			cancellationToken);

	[GraphQLName("saleHistory")]
	[RequireAllPermissions(PermissionCodes.SALES_GET)]
	public async Task<IReadOnlyList<GqlProductSaleHistory>> GetSaleHistoryAsync(
		GqlProductSaleHistoryInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetProductSaleHistoryQuery(
				Id,
				input.Pagination,
				input.StorageCode,
				input.OrganizationId,
				input.CurrencyId,
				input.SortBy.ToSortExpressions(),
				input.ShowCrosses ?? false),
			cancellationToken);

		return result.History.Select(history => new GqlProductSaleHistory(history)).ToArray();
	}

	private async Task<ProductDto> GetProductAsync(
		IProductByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> _product ?? await loader.LoadAsync(Id, cancellationToken) ??
			throw new ProductNotFoundException(Id);
}
