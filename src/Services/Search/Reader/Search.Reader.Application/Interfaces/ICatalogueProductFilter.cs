using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Application.Interfaces;

public interface ICatalogueProductFilter
{
	string? Query { get; }

	IReadOnlySet<SearchMatchType> SkuModes { get; }

	IReadOnlySet<SearchMatchType> NameModes { get; }

	IReadOnlyCollection<int> ProducerIds { get; }

	IReadOnlyCollection<int>? ProductGroupIds { get; }

	ProductAttributeCriteria? ProductCriteria { get; }
}
