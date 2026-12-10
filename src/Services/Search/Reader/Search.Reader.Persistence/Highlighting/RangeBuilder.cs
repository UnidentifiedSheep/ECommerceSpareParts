using System.Buffers;

namespace Search.Reader.Persistence.Highlighting;

internal ref struct RangeBuilder(Span<(int Start, int End)> initial)
{
	private Span<(int Start, int End)> _items = initial;
	private (int Start, int End)[]? _rented;

	public int Count { get; private set; }

	public void Add(int start, int end)
	{
		if (end <= start) return;
		if (Count == _items.Length) Grow();
		_items[Count++] = (start, end);
	}

	public void AddRange(scoped ReadOnlySpan<(int Start, int End)> ranges)
	{
		foreach (var (start, end) in ranges)
			Add(start, end);
	}

	public readonly ReadOnlySpan<(int Start, int End)> Items => _items[..Count];

	public ReadOnlySpan<(int Start, int End)> Merge()
	{
		var items = _items[..Count];
		items.Sort(static (left, right) => left.Start.CompareTo(right.Start));
		var merged = 0;
		foreach (var range in items)
		{
			if (merged > 0 && range.Start <= items[merged - 1].End)
				items[merged - 1].End = Math.Max(items[merged - 1].End, range.End);
			else
				items[merged++] = range;
		}

		return items[..merged];
	}

	public void Dispose()
	{
		if (_rented is not null)
			ArrayPool<(int Start, int End)>.Shared.Return(_rented);
	}

	private void Grow()
	{
		var next = ArrayPool<(int Start, int End)>.Shared.Rent(Math.Max(16, _items.Length * 2));
		_items.CopyTo(next);
		if (_rented is not null)
			ArrayPool<(int Start, int End)>.Shared.Return(_rented);
		_rented = next;
		_items = next;
	}
}
