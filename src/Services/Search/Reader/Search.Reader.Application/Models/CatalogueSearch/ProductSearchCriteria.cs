using Application.Common.Models;
using Application.Common.Querying;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Application.Models.CatalogueSearch;

public sealed record ProductSearchCriteria
{
	public required CatalogueTextCriteria Text { get; init; }

	public IReadOnlyCollection<int> ProducerIds { get; init; } = [];

	public IReadOnlyCollection<int> ProductGroupIds { get; init; } = [];

	public ProductAttributeCriteria? Attributes { get; init; }

	public required Pagination Pagination { get; init; }

	public IReadOnlyCollection<SortExpression> SortBy { get; init; } = [];

	public bool IsUnfiltered
		=> string.IsNullOrWhiteSpace(Text.Query) &&
			ProducerIds.Count == 0 &&
			ProductGroupIds.Count == 0 &&
			(Attributes is null || Attributes.IsEmpty);
}
