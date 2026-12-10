using Lucene.Net.Documents;
using Lucene.Net.Search;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public sealed class DoubleIndexField<TEntity> : NumericIndexField<TEntity, double, DoubleIndexField<TEntity>>
{
	internal DoubleIndexField(string name, ValueGetter<TEntity, double> getter) : base(name, getter)
	{
	}

	private protected override SortFieldType SortType => SortFieldType.DOUBLE;

	private protected override double MinValue => double.MinValue;

	private protected override double MaxValue => double.MaxValue;

	public override Query Range(
		double? min,
		double? max,
		bool minInclusive = true,
		bool maxInclusive = true)
		=> NumericRangeQuery.NewDoubleRange(Name, min, max, minInclusive, maxInclusive);

	private protected override void SetMissingValue(SortField sort, double value)
		=> sort.SetMissingValue(value);

	private protected override void WriteValue(Document document, double value)
		=> document.Add(new DoubleField(Name, value, Field.Store.NO));

	private protected override void WriteDocValue(Document document, double value)
		=> document.Add(new DoubleDocValuesField(Name, value));
}
