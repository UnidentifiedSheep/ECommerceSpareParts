using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Index.Interfaces;

namespace Search.Index.Fields;

public sealed class IdIndexField<TEntity, TKey> : IndexField<TEntity>, ISortableIndexField where TKey : notnull
{
	private readonly Func<TEntity, TKey> _getter;
	private readonly Func<TKey, string> _format;
	private readonly Func<TKey, Field> _docValue;
	private readonly SortFieldType _sortType;

	internal IdIndexField(
		Func<TEntity, TKey> getter,
		Func<TKey, string> format,
		Func<TKey, Field> docValue,
		SortFieldType sortType) : base(IndexFieldNames.Id)
	{
		_getter = getter;
		_format = format;
		_docValue = docValue;
		_sortType = sortType;
	}

	public string Format(TKey key) => _format(key);

	public Term Term(TKey key) => new(Name, _format(key));

	public SortField Sort(bool descending = false) => new(Name, _sortType, descending);

	internal Term TermOf(TEntity entity) => Term(_getter(entity));

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		var key = _getter(entity);
		document.Add(new StringField(Name, _format(key), Field.Store.NO));
		document.Add(_docValue(key));
		return true;
	}
}
