using Application.Common.Models;
using Application.Common.Querying;
using Search.Enums;

namespace Search.Reader.Application.Models.CatalogueSearch;

public sealed record CatalogueCandidateSearchCriteria
{
	public required CatalogueTextCriteria Text { get; init; }

	public IReadOnlyCollection<int> ProducerIds { get; init; } = [];

	public CandidateMappingStatus MappingStatus { get; init; } = CandidateMappingStatus.Unmapped;

	public required Pagination Pagination { get; init; }

	public IReadOnlyCollection<SortExpression> SortBy { get; init; } = [];
}
