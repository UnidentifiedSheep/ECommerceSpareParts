using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using Lucene.Net.Documents;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Index.Interfaces;

namespace Search.Index.Fields;

public sealed class KeyedIndexField<TEntity, TItem, TKey> : IndexField<TEntity>, IKeyedSortableIndexField
	where TKey : notnull
{
	private const char ValueSeparator = '\u001f';

	private readonly Func<TEntity, IEnumerable<TItem>> _items;
	private readonly Func<TItem, TKey> _key;
	private Func<TItem, string?>? _keyword;
	private Func<TItem, double?>? _number;
	private bool _numberSortable;
	private double? _numberSortMissing;
	private bool _summary;
	private Func<TItem, string?>? _values;

	internal KeyedIndexField(string name, Func<TEntity, IEnumerable<TItem>> items, Func<TItem, TKey> key)
		: base(name)
	{
		_items = items;
		_key = key;
	}

	public KeyedIndexEntry this[TKey entryKey]
		=> new(
			$"{Name}.{KeyText(entryKey)}",
			_keyword is not null,
			_number is not null,
			_numberSortable);

	public string SummaryName => _summary ? $"{Name}._summary" : throw NotConfigured("summary");

	public string ValuesName => _values is not null ? $"{Name}._values" : throw NotConfigured("values");

	public BytesRef ValuesFrom(TKey key) => new($"{KeyText(key)}{ValueSeparator}");

	public BytesRef ValuesTo(TKey key) => new($"{KeyText(key)}{(char)(ValueSeparator + 1)}");

	public (string Keyword, string Display) ValueOf(BytesRef term)
	{
		var text = term.Utf8ToString();
		var keywordStart = text.IndexOf(ValueSeparator) + 1;
		var displayStart = text.IndexOf(ValueSeparator, keywordStart) + 1;
		return (text[keywordStart..(displayStart - 1)], text[displayStart..]);
	}

	public KeyedIndexField<TEntity, TItem, TKey> WithValues(Func<TItem, string?> display)
	{
		if (_keyword is null)
			throw NotConfigured("a keyword value");
		_values = display;
		return this;
	}

	public KeyedIndexField<TEntity, TItem, TKey> WithKeyword(Func<TItem, string?> selector)
	{
		_keyword = selector;
		return this;
	}

	public KeyedIndexField<TEntity, TItem, TKey> WithNumber(
		Func<TItem, double?> selector,
		bool sortable = false,
		double? sortMissing = null)
	{
		_number = selector;
		_numberSortable = sortable;
		_numberSortMissing = sortMissing;
		return this;
	}

	internal void EnableSummary()
	{
		if (typeof(TKey) != typeof(int))
			throw new InvalidOperationException($"Summary of index field '{Name}' requires int keys.");
		_summary = true;
	}

	public SortField Sort(TKey key, bool descending = false)
	{
		if (key is string text && string.IsNullOrWhiteSpace(text))
			throw new ArgumentException($"Key of index field '{Name}' must not be empty.", nameof(key));
		return this[key].Sort(descending, _numberSortMissing);
	}

	SortField IKeyedSortableIndexField.Sort(object key, bool descending)
		=> key is TKey typed
			? Sort(typed, descending)
			: throw new ArgumentException($"Key of index field '{Name}' must be {typeof(TKey).Name}.", nameof(key));

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		var written = new HashSet<TKey>();
		var summary = _summary ? new ArrayBufferWriter<byte>() : null;
		foreach (var item in _items(entity))
		{
			var itemKey = _key(item);
			if (!written.Add(itemKey)) continue;
			var entry = this[itemKey];
			document.Add(new StringField(IndexFieldNames.Exists, entry.Name, Field.Store.NO));
			if (_keyword?.Invoke(item) is { } text)
			{
				document.Add(new StringField(entry.KeywordName, text, Field.Store.NO));
				if (_values?.Invoke(item) is { } display)
					document.Add(new SortedSetDocValuesField(
						ValuesName,
						new BytesRef($"{KeyText(itemKey)}{ValueSeparator}{text}{ValueSeparator}{display}")));
			}
			var number = _number?.Invoke(item);
			if (summary is not null)
				KeyedSummaryCodec.Write(summary, Unsafe.As<TKey, int>(ref itemKey), number);
			if (number is not { } value) continue;
			document.Add(new DoubleField(entry.NumberName, value, Field.Store.NO));
			if (_numberSortable)
				document.Add(new DoubleDocValuesField(entry.NumberName, value));
		}

		if (summary is { WrittenCount: > 0 })
			document.Add(new BinaryDocValuesField(SummaryName, new BytesRef(summary.WrittenSpan.ToArray())));

		return written.Count > 0;
	}

	private static string KeyText(TKey key) => Convert.ToString(key, CultureInfo.InvariantCulture)!;
}

public static class KeyedIndexFieldExtensions
{
	public static KeyedIndexField<TEntity, TItem, int> WithSummary<TEntity, TItem>(
		this KeyedIndexField<TEntity, TItem, int> field)
	{
		field.EnableSummary();
		return field;
	}
}
