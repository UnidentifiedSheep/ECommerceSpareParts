using Application.Common.Extensions;
using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Entities.Sale.Sale;
using Main.Modules.Identity.Abstractions.Interfaces;
using Main.Modules.Product.Abstractions;
using Main.Modules.Sale.Application.Interfaces.Services;
using Main.Modules.Sale.Application.Models;
using Microsoft.EntityFrameworkCore;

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
		var term = searchTerm.Trim();
		var pattern = LikePattern.Contains(term);
		var productIds = productSearch.MatchingIds(term);
		var userIds = userSearch.MatchingIds(term);

		var byComment = sales.Query
			.Where(sale => EF.Functions.ILike(sale.Comment!, pattern, "\\"))
			.Select(sale => sale.Id);

		var byBuyer = sales.Query
			.Where(sale => userIds.Contains(sale.UserId))
			.Select(sale => sale.Id);

		var byContentComment = contents.Query
			.Where(content => EF.Functions.ILike(content.Comment!, pattern, "\\"))
			.Select(content => content.SaleId);

		var byProduct = contents.Query
			.Where(content => productIds.Contains(content.ProductId))
			.Select(content => content.SaleId);

		var matchingIds = byComment
			.Concat(byBuyer)
			.Concat(byContentComment)
			.Concat(byProduct);

		return query.Where(sale => matchingIds.Contains(sale.Id));
	}
}
