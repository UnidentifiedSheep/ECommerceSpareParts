using Lucene.Net.Analysis;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Index.Analysis;
using Search.Index.Interfaces;

namespace Search.Index.Fields;

public sealed class KeywordIndexField<TEntity> : IndexField<TEntity, KeywordIndexField<TEntity>>, ISortableIndexField
{
	private readonly Func<TEntity, IEnumerable<string>> _values;
	private readonly bool _isMultiValued;
	private bool _lowercase;
	private int? _ignoreAbove;
	private TextIndexField<TEntity>? _prefix;
	private TextIndexField<TEntity>? _contains;

	internal KeywordIndexField(string name, Func<TEntity, IEnumerable<string>> values, bool isMultiValued)
		: base(name)
	{
		_values = values;
		_isMultiValued = isMultiValued;
	}

	public TextIndexField<TEntity> Prefix => _prefix ?? throw NotConfigured("a prefix subfield");

	public TextIndexField<TEntity> Contains => _contains ?? throw NotConfigured("a contains subfield");

	private protected override bool CanBeSortable => !_isMultiValued;

	public KeywordIndexField<TEntity> Lowercase()
	{
		_lowercase = true;
		return this;
	}

	public KeywordIndexField<TEntity> IgnoreAbove(int length)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
		_ignoreAbove = length;
		return this;
	}

	public KeywordIndexField<TEntity> WithPrefix()
	{
		_prefix = new TextIndexField<TEntity>(
			$"{Name}.prefix",
			_values,
			_isMultiValued,
			CatalogueAnalyzers.Prefix,
			CatalogueAnalyzers.Search);
		return this;
	}

	public KeywordIndexField<TEntity> WithContains()
	{
		_contains = new TextIndexField<TEntity>(
			$"{Name}.contains",
			_values,
			_isMultiValued,
			CatalogueAnalyzers.Contains,
			CatalogueAnalyzers.Search);
		return this;
	}

	public string Normalize(string value) => _lowercase ? value.ToLowerInvariant() : value;

	public Term Term(string value) => new(Name, Normalize(value));

	public SortField Sort(bool descending = false)
	{
		EnsureSortable();
		return new SortField(Name, SortFieldType.STRING, descending);
	}

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		var written = false;
		foreach (var value in _values(entity))
		{
			if (value is null) continue;
			var normalized = Normalize(value);
			if (_ignoreAbove is { } limit && normalized.Length > limit) continue;
			document.Add(new StringField(Name, normalized, Field.Store.NO));
			if (IsSortable)
				document.Add(new SortedDocValuesField(Name, new BytesRef(normalized)));
			written = true;
		}

		_prefix?.Write(document, entity);
		_contains?.Write(document, entity);
		return written;
	}

	internal override void CollectAnalyzers(IDictionary<string, Analyzer> analyzers)
	{
		_prefix?.CollectAnalyzers(analyzers);
		_contains?.CollectAnalyzers(analyzers);
	}
}
