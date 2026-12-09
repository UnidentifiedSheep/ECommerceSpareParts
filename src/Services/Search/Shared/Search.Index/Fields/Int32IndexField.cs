using Lucene.Net.Documents;
using Lucene.Net.Search;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public sealed class Int32IndexField<TEntity> : NumericIndexField<TEntity, int, Int32IndexField<TEntity>>
{
	internal Int32IndexField(string name, ValueGetter<TEntity, int> getter) : base(name, getter)
	{
	}

	private protected override SortFieldType SortType => SortFieldType.INT32;

	private protected override int MinValue => int.MinValue;

	private protected override int MaxValue => int.MaxValue;

	public override Query Range(int? min, int? max, bool minInclusive = true, bool maxInclusive = true)
		=> NumericRangeQuery.NewInt32Range(Name, min, max, minInclusive, maxInclusive);

	private protected override void SetMissingValue(SortField sort, int value)
		=> sort.SetMissingValue(value);

	private protected override void WriteValue(Document document, int value)
		=> document.Add(new Int32Field(Name, value, Field.Store.NO));

	private protected override void WriteDocValue(Document document, int value)
		=> document.Add(new NumericDocValuesField(Name, value));
}
