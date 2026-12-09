using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Application.Common.Querying;

public static class TextSearch
{
	public const int MinContainsLength = 3;

	public static IReadOnlyList<string> Words(string term)
		=> term.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

	public static bool IsSearchable(IReadOnlyCollection<string> words)
		=> words.Any(word => word.Length >= MinContainsLength);

	public static IQueryable<T> WhereContainsAllWords<T>(
		this IQueryable<T> query,
		Expression<Func<T, string?>> selector,
		IEnumerable<string> words)
	{
		foreach (var word in words)
		{
			var pattern = LikePattern.Contains(word);
			Expression<Func<string?, bool>> match = value => EF.Functions.ILike(value!, pattern, "\\");
			var body = ReplacingExpressionVisitor.Replace(match.Parameters[0], selector.Body, match.Body);
			query = query.Where(Expression.Lambda<Func<T, bool>>(body, selector.Parameters));
		}

		return query;
	}
}
