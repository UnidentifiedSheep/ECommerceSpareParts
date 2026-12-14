using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Models;
using Application.Common.Querying;
using Search.Reader.Application.Dtos.CatalogueCandidates;
using Search.Reader.Application.Dtos.Products;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Enums;
using CatalogueCandidateDocument = Search.Entities.CatalogueCandidate;
using ProductDocument = Search.Entities.Product;

namespace Search.Reader.Application.Queries.Search.Catalogue;

public sealed record SearchInCatalogueQuery(
	string? Query,
	IReadOnlySet<SearchTarget> Targets,
	IReadOnlySet<SearchMatchType> SkuModes,
	IReadOnlySet<SearchMatchType> NameModes,
	IReadOnlyCollection<int> ProducerIds,
	Pagination Pagination,
	IReadOnlyCollection<SortExpression> ProductSortBy,
	IReadOnlyCollection<SortExpression> CatalogueCandidateSortBy,
	CandidateMappingStatus CandidateMappingStatus = CandidateMappingStatus.Unmapped,
	bool IncludeHighlights = false,
	IReadOnlyCollection<int>? ProductGroupIds = null,
	ProductAttributeCriteria? ProductCriteria = null) : IQuery<SearchInCatalogueResult>, ICatalogueProductFilter;

public sealed record SearchInCatalogueSection<T>(IReadOnlyCollection<T> Items, long Total);

public sealed record SearchInCatalogueResult(
	SearchInCatalogueSection<ProductDto> Products,
	SearchInCatalogueSection<CatalogueCandidateDto> SearchInCatalogueCandidates);

public sealed class SearchInCatalogueHandler(
	IProductSearchRepository productRepository,
	ICatalogueCandidateSearchRepository candidateRepository,
	IProjectionProvider<ProductDocument, ProductDto> productProjection,
	IProjectionProvider<CatalogueCandidateDocument, CatalogueCandidateDto> candidateProjection)
	: IQueryHandler<SearchInCatalogueQuery, SearchInCatalogueResult>
{
	public Task<SearchInCatalogueResult> Handle(
		SearchInCatalogueQuery request,
		CancellationToken cancellationToken)
	{
		var text = new CatalogueTextCriteria
		{
			Query = request.Query?.Trim() ?? string.Empty,
			SkuModes = request.SkuModes,
			NameModes = request.NameModes,
			IncludeHighlights = request.IncludeHighlights
		};
		var producerIds = request.ProducerIds.Distinct().ToArray();

		var products = request.Targets.Contains(SearchTarget.Products)
			? productRepository.Search(new ProductSearchCriteria
			{
				Text = text,
				ProducerIds = producerIds,
				ProductGroupIds = request.ProductGroupIds?.Distinct().ToArray() ?? [],
				Attributes = request.ProductCriteria,
				Pagination = request.Pagination,
				SortBy = request.ProductSortBy
			})
			: new SearchResult<ProductDocument>([], 0);
		var candidates = request.Targets.Contains(SearchTarget.CatalogueCandidates)
			? candidateRepository.Search(new CatalogueCandidateSearchCriteria
			{
				Text = text,
				ProducerIds = producerIds,
				MappingStatus = request.CandidateMappingStatus,
				Pagination = request.Pagination,
				SortBy = request.CatalogueCandidateSortBy
			})
			: new SearchResult<CatalogueCandidateDocument>([], 0);

		return Task.FromResult(new SearchInCatalogueResult(
			new SearchInCatalogueSection<ProductDto>(
				products
					.Hits
					.Select(hit => productProjection.ProjectionFunc(hit.Document) with
					{
						Highlights = hit.Highlights
					})
					.ToArray(),
				products.Total),
			new SearchInCatalogueSection<CatalogueCandidateDto>(
				candidates
					.Hits
					.Select(hit => candidateProjection.ProjectionFunc(hit.Document) with
					{
						Highlights = hit.Highlights
					})
					.ToArray(),
				candidates.Total)));
	}
}
