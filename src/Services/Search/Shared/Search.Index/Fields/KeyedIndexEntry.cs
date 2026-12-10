using Lucene.Net.Index;
using Lucene.Net.Search;

namespace Search.Index.Fields;

public sealed class KeyedIndexEntry
{
	private readonly bool _hasKeyword;
	private readonly bool _hasNumber;
	private readonly bool _numberSortable;

	internal KeyedIndexEntry(string name, bool hasKeyword, bool hasNumber, bool numberSortable)
	{
		Name = name;
		_hasKeyword = hasKeyword;
		_hasNumber = hasNumber;
		_numberSortable = numberSortable;
	}

	public string Name { get; }

	public string KeywordName => _hasKeyword ? Name : throw NotConfigured("a keyword value");

	public string NumberName => _hasNumber
		? _hasKeyword ? $"{Name}.num" : Name
		: throw NotConfigured("a numeric value");

	public Query Exists() => new TermQuery(new Term(IndexFieldNames.Exists, Name));

	public Term Term(string value) => new(KeywordName, value);

	public Query Range(double? min, double? max, bool minInclusive = true, bool maxInclusive = true)
		=> NumericRangeQuery.NewDoubleRange(NumberName, min, max, minInclusive, maxInclusive);

	public SortField Sort(bool descending = false, double? missing = null)
	{
		if (!_numberSortable) throw NotConfigured("numeric sorting");
		var sort = new SortField(NumberName, SortFieldType.DOUBLE, descending);
		sort.SetMissingValue(missing ?? (descending ? double.MinValue : double.MaxValue));
		return sort;
	}

	private InvalidOperationException NotConfigured(string feature)
		=> new($"Keyed index entry '{Name}' is not configured with {feature}.");
}
