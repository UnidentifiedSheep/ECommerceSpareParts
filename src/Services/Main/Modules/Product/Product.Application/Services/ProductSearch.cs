using Application.Common.Interfaces.Repositories;
using Application.Common.Querying;
using Main.Entities.Product.Product.ValueObjects;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Product.Application.Services;

public sealed class ProductSearch(IReadRepository<Entities.Product.Product.Product, int> products)
	: IProductSearch
{
	private const int MinContainsLength = 3;

	public IQueryable<int> MatchingIds(string term)
	{
		var words = term.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		var normalizedSku = Sku.ToNormalized(term);

		var byName = MatchByName(words);
		var bySku = MatchBySku(normalizedSku);

		return (byName, bySku) switch
		{
			({ } name, { } sku) => name.Concat(sku),
			({ } name, null) => name,
			(null, { } sku) => sku,
			_ => products.Query.Where(_ => false).Select(product => product.Id)
		};
	}

	private IQueryable<int>? MatchByName(IReadOnlyCollection<string> words)
	{
		if (!words.Any(word => word.Length >= MinContainsLength))
			return null;

		var query = products.Query;

		foreach (var word in words)
		{
			var pattern = LikePattern.Contains(word);
			query = query.Where(product => EF.Functions.ILike(product.Name.Value, pattern, "\\"));
		}

		return query.Select(product => product.Id);
	}

	private IQueryable<int>? MatchBySku(string normalizedSku)
	{
		if (normalizedSku.Length == 0)
			return null;

		if (normalizedSku.Length < MinContainsLength)
			return products.Query
				.Where(product => product.Sku.NormalizedValue == normalizedSku)
				.Select(product => product.Id);

		var pattern = LikePattern.Contains(normalizedSku);

		return products.Query
			.Where(product => EF.Functions.Like(product.Sku.NormalizedValue, pattern, "\\"))
			.Select(product => product.Id);
	}
}
