using Search.Entities;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Interfaces;

public interface IProductSearchRepository
{
	Task<SearchResult<Product>> Search(CatalogueSearchCriteria criteria, CancellationToken cancellationToken = default);
}
