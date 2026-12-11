using Search.Entities;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Catalogue;
using Search.Reader.Persistence.Execution;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;

namespace Search.Reader.Persistence.Repositories;

internal sealed class CatalogueCandidateSearchRepository(
	ReplicaIndex<CatalogueCandidate> index,
	CatalogueCandidateSearchRequestBuilder builder,
	IEntityHighlighter<CatalogueCandidate> highlighter) : ICatalogueCandidateSearchRepository
{
	public SearchResult<CatalogueCandidate> Search(CatalogueCandidateSearchCriteria criteria)
		=> SearchPages.Execute(index, builder.Build(criteria), highlighter);
}
