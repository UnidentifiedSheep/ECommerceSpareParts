using Search.Entities;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Interfaces;

public interface ICatalogueCandidateSearchRepository
{
	Task<SearchResult<CatalogueCandidate>> Search(
		CatalogueSearchCriteria criteria,
		CancellationToken cancellationToken = default);
}
