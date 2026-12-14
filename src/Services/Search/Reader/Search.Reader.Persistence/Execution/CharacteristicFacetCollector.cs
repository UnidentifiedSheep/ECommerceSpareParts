using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Index.Fields;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Persistence.Execution;

internal sealed class CharacteristicFacetCollector(string summaryField) : ICollector
{
	private const int InitialSize = 2048;

	private readonly BytesRef _scratch = new();
	private int[] _counts = new int[InitialSize];
	private double[] _min = Filled(InitialSize, double.PositiveInfinity);
	private double[] _max = Filled(InitialSize, double.NegativeInfinity);
	private BinaryDocValues? _values;

	public long Hits { get; private set; }

	public bool AcceptsDocsOutOfOrder => true;

	public void SetScorer(Scorer scorer)
	{
	}

	public void SetNextReader(AtomicReaderContext context)
		=> _values = context.AtomicReader.GetBinaryDocValues(summaryField);

	public void Collect(int doc)
	{
		Hits++;
		if (_values is null) return;

		_values.Get(doc, _scratch);
		var reader = KeyedSummaryCodec.Read(_scratch.Bytes.AsSpan(_scratch.Offset, _scratch.Length));
		while (reader.TryRead(out var key, out var number))
			Add(key, 1, number ?? double.PositiveInfinity, number ?? double.NegativeInfinity);
	}

	public IReadOnlyList<CharacteristicFacet> ToFacets()
	{
		var facets = new List<CharacteristicFacet>();
		for (var key = 0; key < _counts.Length; key++)
		{
			if (_counts[key] == 0) continue;
			var numeric = _min[key] <= _max[key]
				? new CharacteristicNumericRange((decimal)_min[key], (decimal)_max[key])
				: null;
			facets.Add(new CharacteristicFacet(key, _counts[key], numeric));
		}

		facets.Sort(static (left, right) => right.ProductCount != left.ProductCount
			? right.ProductCount.CompareTo(left.ProductCount)
			: left.CharacteristicId.CompareTo(right.CharacteristicId));
		return facets;
	}

	private void Add(int key, int count, double min, double max)
	{
		if (key >= _counts.Length) Grow(key);
		_counts[key] += count;
		if (min < _min[key]) _min[key] = min;
		if (max > _max[key]) _max[key] = max;
	}

	private void Grow(int key)
	{
		var size = Math.Max(key + 1, _counts.Length * 2);
		var previous = _counts.Length;
		Array.Resize(ref _counts, size);
		Array.Resize(ref _min, size);
		Array.Resize(ref _max, size);
		_min.AsSpan(previous).Fill(double.PositiveInfinity);
		_max.AsSpan(previous).Fill(double.NegativeInfinity);
	}

	private static double[] Filled(int size, double value)
	{
		var array = new double[size];
		array.AsSpan().Fill(value);
		return array;
	}
}
