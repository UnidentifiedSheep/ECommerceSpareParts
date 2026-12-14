using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Persistence.Execution;

internal sealed class CharacteristicValueCollector(
	string valuesField,
	BytesRef from,
	BytesRef to,
	Func<BytesRef, (string Keyword, string Display)> valueOf) : ICollector
{
	private readonly Dictionary<string, Dictionary<string, long>> _totals = [];
	private readonly BytesRef _scratch = new();
	private SortedSetDocValues? _values;
	private int[] _counts = [];
	private long _low;
	private long _high;

	public long Hits { get; private set; }

	public bool AcceptsDocsOutOfOrder => true;

	public void SetScorer(Scorer scorer)
	{
	}

	public void SetNextReader(AtomicReaderContext context)
	{
		Flush();
		_values = context.AtomicReader.GetSortedSetDocValues(valuesField);
		if (_values is null) return;
		_low = Position(_values.LookupTerm(from));
		_high = Position(_values.LookupTerm(to));
		_counts = new int[_high - _low];
	}

	public void Collect(int doc)
	{
		Hits++;
		if (_counts.Length == 0) return;

		_values!.SetDocument(doc);
		long ord;
		while ((ord = _values.NextOrd()) != SortedSetDocValues.NO_MORE_ORDS)
		{
			if (ord < _low) continue;
			if (ord >= _high) break;
			_counts[ord - _low]++;
		}
	}

	public IReadOnlyList<CharacteristicValueFacet> ToFacets()
	{
		Flush();
		return _totals.Values
			.Select(displays => new CharacteristicValueFacet(
				displays
					.OrderByDescending(display => display.Value)
					.ThenBy(display => display.Key, StringComparer.Ordinal)
					.First()
					.Key,
				displays.Values.Sum()))
			.OrderByDescending(facet => facet.ProductCount)
			.ThenBy(facet => facet.Value, StringComparer.Ordinal)
			.ToArray();
	}

	private void Flush()
	{
		if (_values is not null)
			for (var i = 0; i < _counts.Length; i++)
			{
				if (_counts[i] == 0) continue;
				_values.LookupOrd(_low + i, _scratch);
				var (keyword, display) = valueOf(_scratch);
				if (!_totals.TryGetValue(keyword, out var displays))
					_totals[keyword] = displays = [];
				displays[display] = displays.GetValueOrDefault(display) + _counts[i];
			}

		_values = null;
		_counts = [];
	}

	private static long Position(long lookup) => lookup >= 0 ? lookup : -lookup - 1;
}
