using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Api.GraphQl.DataLoaders;
using Main.Api.GraphQl.Types.Inputs.Product;
using Main.Api.GraphQl.Types.Product;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Dtos.Product.References;
using Main.Modules.Product.Application.Queries.Products;
using Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;
using Main.Modules.Product.Application.Queries.Products.GetProductsByEan;
using MediatR;

namespace Main.Api.GraphQl.Queries;

public sealed class ProductQueries
{
	[GraphQLName("byId")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	[Lookup]
	public async Task<GqlProduct?> GetProductByIdAsync(
		IProductByIdDataLoader loader,
		int id,
		CancellationToken cancellationToken)
	{
		var product = await loader.LoadAsync(id, cancellationToken);
		return product is null ? null : new GqlProduct(product);
	}

	[GraphQLName("byIds")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	public async Task<IReadOnlyList<GqlProduct>> GetProductsByIdsAsync(
		IProductByIdDataLoader loader,
		IReadOnlyCollection<int> ids,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(ids, cancellationToken))
			.OfType<ProductDto>()
			.Select(x => new GqlProduct(x))
			.ToList();

	[GraphQLName("mergePreview")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_EDIT)]
	public async Task<GqlProductMergePreview> GetMergePreviewAsync(
		int sourceId,
		int targetId,
		ISender sender,
		CancellationToken cancellationToken)
		=> new(await sender.Send(new GetProductMergePreviewQuery(sourceId, targetId), cancellationToken));

	[GraphQLName("byEan")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	[RequireAllPermissions(PermissionCodes.ARTICLE_EANS_GET)]
	public async Task<IReadOnlyList<GqlProduct>> GetProductsByEanAsync(
		GqlProductsByEanInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetProductsByEanQuery(input.Ean, input.Pagination),
			cancellationToken);

		return result.Products.Select(product => new GqlProduct(product)).ToArray();
	}

	[GraphQLName("resolve")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	public async Task<IReadOnlyList<GqlResolvedProductReference>> ResolveAsync(
		IReadOnlyList<GqlProductReferenceInput> references,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new ResolveProductReferencesQuery(
				references.Select(reference => new ProductReferenceDto
					{
						Sku = reference.Sku,
						ProducerName = reference.ProducerName,
						Supplier = reference.Supplier
					})
					.ToArray()),
			cancellationToken);

		return result.Products.Select(reference => new GqlResolvedProductReference(reference)).ToArray();
	}
}
