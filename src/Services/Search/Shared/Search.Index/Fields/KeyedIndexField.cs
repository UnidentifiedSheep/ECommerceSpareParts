using System.Globalization;
using Lucene.Net.Documents;

namespace Search.Index.Fields;

public sealed class KeyedIndexField<TEntity, TItem, TKey> : IndexField<TEntity> where TKey : notnull
{
	private readonly Func<TEntity, IEnumerable<TItem>> _items;
	private readonly Func<TItem, TKey> _key;
	private Func<TItem, string?>? _keyword;
	private Func<TItem, double?>? _number;
	private bool _numberSortable;

	internal KeyedIndexField(string name, Func<TEntity, IEnumerable<TItem>> items, Func<TItem, TKey> key)
		: base(name)
	{
		_items = items;
		_key = key;
	}

	public KeyedIndexEntry this[TKey entryKey]
		=> new(
			$"{Name}.{Convert.ToString(entryKey, CultureInfo.InvariantCulture)}",
			_keyword is not null,
			_number is not null,
			_numberSortable);

	public KeyedIndexField<TEntity, TItem, TKey> WithKeyword(Func<TItem, string?> selector)
	{
		_keyword = selector;
		return this;
	}

	public KeyedIndexField<TEntity, TItem, TKey> WithNumber(Func<TItem, double?> selector, bool sortable = false)
	{
		_number = selector;
		_numberSortable = sortable;
		return this;
	}

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		var written = new HashSet<TKey>();
		foreach (var item in _items(entity))
		{
			var itemKey = _key(item);
			if (!written.Add(itemKey)) continue;
			var entry = this[itemKey];
			document.Add(new StringField(IndexFieldNames.Exists, entry.Name, Field.Store.NO));
			if (_keyword?.Invoke(item) is { } text)
				document.Add(new StringField(entry.KeywordName, text, Field.Store.NO));
			if (_number?.Invoke(item) is not { } value) continue;
			document.Add(new DoubleField(entry.NumberName, value, Field.Store.NO));
			if (_numberSortable)
				document.Add(new DoubleDocValuesField(entry.NumberName, value));
		}

		return written.Count > 0;
	}
}
