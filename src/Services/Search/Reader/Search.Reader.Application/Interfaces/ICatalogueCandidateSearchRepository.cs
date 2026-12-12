using Search.Entities;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Interfaces;

public interface ICatalogueCandidateSearchRepository
{
	SearchResult<CatalogueCandidate> Search(CatalogueCandidateSearchCriteria criteria);
}
