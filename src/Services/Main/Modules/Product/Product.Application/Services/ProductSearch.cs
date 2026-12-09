using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Entities.Product.Product.ValueObjects;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Services;

public sealed class ProductSearch(IReadRepository<Entities.Product.Product.Product, int> products)
	: IProductSearch
{
	public IQueryable<int> MatchingIds(string term)
	{
		var byName = MatchByName(TextSearch.Words(term));
		var bySku = MatchBySku(Sku.ToNormalized(term));

		return (byName, bySku) switch
		{
			({ } name, { } sku) => name.Concat(sku),
			({ } name, null) => name,
			(null, { } sku) => sku,
			_ => products.Query.Where(_ => false).Select(product => product.Id)
		};
	}

	private IQueryable<int>? MatchByName(IReadOnlyCollection<string> words)
		=> TextSearch.IsSearchable(words)
			? products.Query
				.WhereContainsAllWords(product => product.Name.Value, words)
				.Select(product => product.Id)
			: null;

	private IQueryable<int>? MatchBySku(string normalizedSku)
	{
		if (normalizedSku.Length == 0)
			return null;

		if (normalizedSku.Length < TextSearch.MinContainsLength)
			return products.Query
				.Where(product => product.Sku.NormalizedValue == normalizedSku)
				.Select(product => product.Id);

		var pattern = LikePattern.Contains(normalizedSku);

		return products.Query
			.Where(product => EF.Functions.Like(product.Sku.NormalizedValue, pattern, "\\"))
			.Select(product => product.Id);
	}
}
