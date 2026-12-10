using Lucene.Net.Documents;
using Lucene.Net.Search;
using Search.Index.Selectors;

namespace Search.Index.Fields;

public sealed class DateIndexField<TEntity> : NumericIndexField<TEntity, DateTime, DateIndexField<TEntity>>
{
	internal DateIndexField(string name, ValueGetter<TEntity, DateTime> getter) : base(name, getter)
	{
	}

	private protected override SortFieldType SortType => SortFieldType.INT64;

	private protected override DateTime MinValue => DateTime.MinValue;

	private protected override DateTime MaxValue => DateTime.MaxValue;

	public override Query Range(
		DateTime? min,
		DateTime? max,
		bool minInclusive = true,
		bool maxInclusive = true)
		=> NumericRangeQuery.NewInt64Range(
			Name,
			min is { } from ? ToTicks(from) : null,
			max is { } to ? ToTicks(to) : null,
			minInclusive,
			maxInclusive);

	private protected override void SetMissingValue(SortField sort, DateTime value)
		=> sort.SetMissingValue(ToTicks(value));

	private protected override void WriteValue(Document document, DateTime value)
		=> document.Add(new Int64Field(Name, ToTicks(value), Field.Store.NO));

	private protected override void WriteDocValue(Document document, DateTime value)
		=> document.Add(new NumericDocValuesField(Name, ToTicks(value)));

	private static long ToTicks(DateTime value)
		=> value.Kind == DateTimeKind.Local ? value.ToUniversalTime().Ticks : value.Ticks;
}
