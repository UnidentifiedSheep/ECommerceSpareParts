using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public abstract class NumericIndexField<TEntity, TValue, TSelf> : IndexField<TEntity>
	where TValue : struct
	where TSelf : NumericIndexField<TEntity, TValue, TSelf>
{
	private readonly ValueGetter<TEntity, TValue> _getter;
	private bool _sortable;
	private bool _tracksExistence;

	private protected NumericIndexField(string name, ValueGetter<TEntity, TValue> getter) : base(name)
		=> _getter = getter;

	private protected abstract SortFieldType SortType { get; }

	private protected abstract TValue MinValue { get; }

	private protected abstract TValue MaxValue { get; }

	public TSelf Sortable()
	{
		_sortable = true;
		return (TSelf)this;
	}

	public TSelf TrackExistence()
	{
		_tracksExistence = true;
		return (TSelf)this;
	}

	public Query Exists()
	{
		if (!_tracksExistence) throw NotConfigured("existence tracking");
		return new TermQuery(new Term(IndexFieldNames.Exists, Name));
	}

	public Query Equal(TValue value) => Range(value, value);

	public abstract Query Range(
		TValue? min,
		TValue? max,
		bool minInclusive = true,
		bool maxInclusive = true);

	public SortField Sort(bool descending = false, TValue? missing = null)
	{
		if (!_sortable) throw NotConfigured("sorting");
		var sort = new SortField(Name, SortType, descending);
		SetMissingValue(sort, missing ?? (descending ? MinValue : MaxValue));
		return sort;
	}

	private protected abstract void SetMissingValue(SortField sort, TValue value);

	private protected abstract void WriteValue(Document document, TValue value);

	private protected abstract void WriteDocValue(Document document, TValue value);

	internal override void Write(Document document, TEntity entity)
	{
		if (!_getter(entity, out var value)) return;
		WriteValue(document, value);
		if (_sortable) WriteDocValue(document, value);
		if (_tracksExistence)
			document.Add(new StringField(IndexFieldNames.Exists, Name, Field.Store.NO));
	}
}
