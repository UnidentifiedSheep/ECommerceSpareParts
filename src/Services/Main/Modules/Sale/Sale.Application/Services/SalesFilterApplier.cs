using Application.Common.Extensions;
using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Entities.Sale.Sale;
using Main.Modules.Identity.Abstractions.Interfaces;
using Main.Modules.Product.Abstractions;
using Main.Modules.Sale.Application.Interfaces.Services;
using Main.Modules.Sale.Application.Models;

namespace Main.Modules.Sale.Application.Services;

public sealed class SalesFilterApplier(
	IReadRepository<Entities.Sale.Sale.Sale, Guid> sales,
	IReadRepository<SaleContent, int> contents,
	IUserSearch userSearch,
	IProductSearch productSearch) : ISalesFilterApplier
{
	public IQueryable<Entities.Sale.Sale.Sale> Apply(
		IQueryable<Entities.Sale.Sale.Sale> query,
		SalesFilter filter)
	{
		if (filter.States.Count > 0)
			query = query.Where(x => filter.States.Contains(x.State));

		if (filter.DateRange.Min.HasValue)
			query = query.Where(x => x.SaleDatetime >= filter.DateRange.Min.Value);

		if (filter.DateRange.Max.HasValue)
			query = query.Where(x => x.SaleDatetime <= filter.DateRange.Max.Value);

		if (filter.CurrencyIds.Count > 0)
			query = query.Where(x => filter.CurrencyIds.Contains(x.CurrencyId));

		if (filter.OrganizationIds.Count > 0)
			query = query.Where(x => filter.OrganizationIds.Contains(x.OrganizationId));

		if (filter.ProductIds.Count > 0)
			query = query.Where(x => x.Contents.Any(z => filter.ProductIds.Contains(z.ProductId)));

		if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
			query = ApplySearchTerm(query, filter.SearchTerm);

		return query.SortBy(filter.SortBy);
	}

	private IQueryable<Entities.Sale.Sale.Sale> ApplySearchTerm(
		IQueryable<Entities.Sale.Sale.Sale> query,
		string searchTerm)
	{
		var userIds = userSearch.MatchingIds(searchTerm);
		var productIds = productSearch.MatchingIds(searchTerm);

		var matchingIds = sales.Query
			.Where(sale => userIds.Contains(sale.UserId))
			.Select(sale => sale.Id)
			.Concat(contents.Query
				.Where(content => productIds.Contains(content.ProductId))
				.Select(content => content.SaleId));

		var words = TextSearch.Words(searchTerm);
		if (TextSearch.IsSearchable(words))
			matchingIds = matchingIds
				.Concat(sales.Query
					.WhereContainsAllWords(sale => sale.Comment, words)
					.Select(sale => sale.Id))
				.Concat(contents.Query
					.WhereContainsAllWords(content => content.Comment, words)
					.Select(content => content.SaleId));

		return query.Where(sale => matchingIds.Contains(sale.Id));
	}
}
