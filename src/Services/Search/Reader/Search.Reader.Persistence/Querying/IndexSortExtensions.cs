using Application.Common;
using Application.Common.Extensions;
using Application.Common.Querying;
using Exceptions;
using Lucene.Net.Search;
using Search.Index;

namespace Search.Reader.Persistence.Querying;

internal static class IndexSortExtensions
{
	public static Sort ToSort<TEntity>(this IndexSchema<TEntity> schema, IReadOnlyCollection<SortExpression> sortBy)
		where TEntity : class
	{
		if (sortBy.Count == 0) return new Sort(SortField.FIELD_SCORE, schema.SortById());
		try
		{
			return new Sort(SortByExtensions.ParseSorts<TEntity>(sortBy)
				.Select(sort => schema.Sort(sort.KeySelector, sort.Desc))
				.Append(schema.SortById())
				.ToArray());
		}
		catch (ArgumentException exception)
		{
			throw new InvalidInputException(SortingInvalidMessage.Create(exception.Message), exception.Message);
		}
	}
}
