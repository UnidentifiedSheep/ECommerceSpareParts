using Application.Common.Models;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Extensions;

public static class CatalogueProductFilterExtensions
{
	public static ProductSearchCriteria ToProductSearchCriteria(this ICatalogueProductFilter filter)
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = filter.Query?.Trim() ?? string.Empty,
				SkuModes = filter.SkuModes,
				NameModes = filter.NameModes
			},
			ProducerIds = filter.ProducerIds.Distinct().ToArray(),
			ProductGroupIds = filter.ProductGroupIds?.Distinct().ToArray() ?? [],
			Attributes = filter.ProductCriteria,
			Pagination = new Pagination(0, 0)
		};
}
