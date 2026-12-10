using System.Globalization;
using Lucene.Net.Search;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Persistence.Querying;

internal delegate Query DoubleRange(double? min, double? max, bool minInclusive, bool maxInclusive);

internal static class RangeQuery
{
	public static void AddTo<T>(BooleanQuery filter, DoubleRange range, RangeCriteria<T> criteria, decimal scale = 1m)
		where T : struct, IComparable<T>
	{
		if (criteria.Gt is { } gt) filter.Add(range(Normalize(gt, scale), null, false, true), Occur.MUST);
		if (criteria.Gte is { } gte) filter.Add(range(Normalize(gte, scale), null, true, true), Occur.MUST);
		if (criteria.Lt is { } lt) filter.Add(range(null, Normalize(lt, scale), true, false), Occur.MUST);
		if (criteria.Lte is { } lte) filter.Add(range(null, Normalize(lte, scale), true, true), Occur.MUST);
	}

	private static double Normalize<T>(T value, decimal scale) where T : struct
	{
		try
		{
			return (double)(Convert.ToDecimal(value, CultureInfo.InvariantCulture) * scale);
		}
		catch (OverflowException)
		{
			return Convert.ToDouble(value, CultureInfo.InvariantCulture) * (double)scale;
		}
	}
}
