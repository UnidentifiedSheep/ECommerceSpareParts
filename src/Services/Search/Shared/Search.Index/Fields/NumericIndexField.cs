using Lucene.Net.Documents;
using Lucene.Net.Search;
using Search.Index.Interfaces;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public abstract class NumericIndexField<TEntity, TValue, TSelf> : IndexField<TEntity, TSelf>, ISortableIndexField
	where TValue : struct
	where TSelf : NumericIndexField<TEntity, TValue, TSelf>
{
	private readonly ValueGetter<TEntity, TValue> _getter;

	private protected NumericIndexField(string name, ValueGetter<TEntity, TValue> getter) : base(name)
		=> _getter = getter;

	private protected abstract SortFieldType SortType { get; }

	private protected abstract TValue MinValue { get; }

	private protected abstract TValue MaxValue { get; }

	public Query Equal(TValue value) => Range(value, value);

	public abstract Query Range(
		TValue? min,
		TValue? max,
		bool minInclusive = true,
		bool maxInclusive = true);

	public SortField Sort(bool descending = false, TValue? missing = null)
	{
		EnsureSortable();
		var sort = new SortField(Name, SortType, descending);
		SetMissingValue(sort, missing ?? (descending ? MinValue : MaxValue));
		return sort;
	}

	SortField ISortableIndexField.Sort(bool descending) => Sort(descending);

	private protected abstract void SetMissingValue(SortField sort, TValue value);

	private protected abstract void WriteValue(Document document, TValue value);

	private protected abstract void WriteDocValue(Document document, TValue value);

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		if (!_getter(entity, out var value)) return false;
		WriteValue(document, value);
		if (IsSortable) WriteDocValue(document, value);
		return true;
	}
}
