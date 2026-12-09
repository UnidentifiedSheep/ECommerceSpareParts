using Lucene.Net.Documents;
using Lucene.Net.Search;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public sealed class Int64IndexField<TEntity> : NumericIndexField<TEntity, long, Int64IndexField<TEntity>>
{
	internal Int64IndexField(string name, ValueGetter<TEntity, long> getter) : base(name, getter)
	{
	}

	private protected override SortFieldType SortType => SortFieldType.INT64;

	private protected override long MinValue => long.MinValue;

	private protected override long MaxValue => long.MaxValue;

	public override Query Range(long? min, long? max, bool minInclusive = true, bool maxInclusive = true)
		=> NumericRangeQuery.NewInt64Range(Name, min, max, minInclusive, maxInclusive);

	private protected override void SetMissingValue(SortField sort, long value)
		=> sort.SetMissingValue(value);

	private protected override void WriteValue(Document document, long value)
		=> document.Add(new Int64Field(Name, value, Field.Store.NO));

	private protected override void WriteDocValue(Document document, long value)
		=> document.Add(new NumericDocValuesField(Name, value));
}
