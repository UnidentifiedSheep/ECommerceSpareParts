using Enums;
using GraphQL.Common.Attributes;
using GraphQL.Common.Extensions;
using HotChocolate;
using MediatR;
using Search.Reader.Api.GraphQl.Types;
using Search.Reader.Api.GraphQl.Types.Characteristics;
using Search.Reader.Api.GraphQl.Types.Highlights;
using Search.Reader.Api.GraphQl.Types.Inputs.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Queries.Search.Catalogue;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristics;
using Search.Reader.Application.Queries.Search.CatalogueCharacteristicValues;
using Search.Enums;

namespace Search.Reader.Api.GraphQl.Queries;

public sealed class CatalogueQueries
{
	[GraphQLName("search")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN, PermissionCodes.CATALOGUE_CANDIDATES_REVIEW)]
	public async Task<GqlCatalogueSearchResult> SearchAsync(
		ISender sender,
		GqlCatalogueSearchInput input,
		CancellationToken ct)
	{
		var result = await sender.Send(
			new SearchInCatalogueQuery(
				input.Query,
				input.Targets.ToHashSet(),
				(input.SkuModes ?? CatalogueSearchDefaults.SkuModes).ToHashSet(),
				(input.NameModes ?? CatalogueSearchDefaults.NameModes).ToHashSet(),
				input.ProducerIds ?? [],
				input.Pagination,
				input.ProductSortBy.ToSortExpressions(),
				input.CatalogueCandidateSortBy.ToSortExpressions(),
				input.CandidateMappingStatus ?? CandidateMappingStatus.Unmapped,
				input.IncludeHighlights ?? false,
				input.ProductGroupIds ?? [],
				input.ProductCriteria?.ToCriteria()),
			ct);

		return new GqlCatalogueSearchResult
		{
			Products = new GqlSearchCatalogueSection<GqlProduct>
			{
				Total = result.Products.Total,
				Items = result
					.Products
					.Items
					.Select(x => new GqlSearchCatalogueSectionItem<GqlProduct>
					{
						Item = new GqlProduct(x.Id), Highlights = GqlHighlights.From(x.Highlights)
					})
					.ToArray()
			},
			Candidates = new GqlSearchCatalogueSection<GqlCatalogueCandidate>
			{
				Total = result.SearchInCatalogueCandidates.Total,
				Items = result
					.SearchInCatalogueCandidates
					.Items
					.Select(x => new GqlSearchCatalogueSectionItem<GqlCatalogueCandidate>
					{
						Item = new GqlCatalogueCandidate(x.Id), Highlights = GqlHighlights.From(x.Highlights)
					})
					.ToArray()
			}
		};
	}

	[GraphQLName("characteristics")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	[GraphQLNonNullType(false, false)]
	public async Task<IReadOnlyCollection<GqlCharacteristicFacet>> GetCharacteristicsAsync(
		ISender sender,
		GqlCatalogueProductFilterInput filter,
		CancellationToken ct)
	{
		var result = await sender.Send(
			new GetCatalogueCharacteristicsQuery(
				filter.Query,
				(filter.SkuModes ?? CatalogueSearchDefaults.SkuModes).ToHashSet(),
				(filter.NameModes ?? CatalogueSearchDefaults.NameModes).ToHashSet(),
				filter.ProducerIds ?? [],
				filter.ProductGroupIds ?? [],
				filter.ProductCriteria?.ToCriteria()),
			ct);

		return result.Characteristics
			.Select(facet => new GqlCharacteristicFacet
			{
				CharacteristicId = facet.CharacteristicId,
				Name = facet.Name,
				ProductCount = facet.ProductCount,
				Numeric = facet.Numeric is { } numeric
					? new GqlCharacteristicNumericRange { Min = numeric.Min, Max = numeric.Max }
					: null
			})
			.ToArray();
	}

	[GraphQLName("characteristicValues")]
	[RequireAllPermissions(PermissionCodes.ARTICLES_GET_MAIN)]
	public async Task<GqlCharacteristicValues> GetCharacteristicValuesAsync(
		ISender sender,
		int characteristicId,
		GqlCatalogueProductFilterInput filter,
		CancellationToken ct)
	{
		var result = await sender.Send(
			new GetCatalogueCharacteristicValuesQuery(
				characteristicId,
				filter.Query,
				(filter.SkuModes ?? CatalogueSearchDefaults.SkuModes).ToHashSet(),
				(filter.NameModes ?? CatalogueSearchDefaults.NameModes).ToHashSet(),
				filter.ProducerIds ?? [],
				filter.ProductGroupIds ?? [],
				filter.ProductCriteria?.ToCriteria()),
			ct);

		return new GqlCharacteristicValues
		{
			CharacteristicId = result.CharacteristicId,
			Name = result.Name,
			Total = result.Total,
			Values = result.Values
				.Select(value => new GqlCharacteristicValue { Value = value.Value, ProductCount = value.ProductCount })
				.ToArray()
		};
	}
}
