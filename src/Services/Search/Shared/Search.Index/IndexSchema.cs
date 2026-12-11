using System.Globalization;
using System.Linq.Expressions;
using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Miscellaneous;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Index.Analysis;
using Search.Index.Fields;
using Search.Index.Interfaces;
using Search.Index.Selectors;

namespace Search.Index;

public abstract class IndexSchema<TEntity> where TEntity : class
{
	private readonly List<IndexField<TEntity>> _fields = [];
	private readonly HashSet<string> _names = [];
	private readonly Dictionary<string, IndexField<TEntity>> _fieldsBySource = [];
	private readonly Lazy<Analyzer> _analyzer;
	private Func<TEntity, Term>? _idTerm;
	private ISortableIndexField? _id;

	protected IndexSchema() => _analyzer = new Lazy<Analyzer>(BuildAnalyzer);

	public abstract string IndexName { get; }

	public abstract int Version { get; }

	public string VersionedName => $"{IndexName}-v{Version}";

	public Analyzer Analyzer => _analyzer.Value;

	public virtual Query? Hidden => null;

	public IReadOnlyList<IndexField<TEntity>> Fields => _fields;

	public Term IdTerm(TEntity entity) => (_idTerm ?? throw MissingId())(entity);

	public SortField SortById(bool descending = false) => (_id ?? throw MissingId()).Sort(descending);

	public SortField Sort(LambdaExpression keySelector, bool descending)
	{
		var parameter = keySelector.Parameters[0];
		var body = SelectorPath.StripConversions(keySelector.Body);
		if (body is MethodCallExpression
			{
				Method.Name: "get_Item",
				Object: { } owner,
				Arguments: [ConstantExpression { Value: { } key }]
			} &&
			SelectorPath.TryGetPath(owner, parameter) is { } keyedPath)
			return FindBySource(keyedPath, keySelector) is IKeyedSortableIndexField keyed
				? keyed.Sort(key, descending)
				: throw NotSortable(keySelector);

		return SelectorPath.TryGetPath(body, parameter) is { } path &&
			FindBySource(path, keySelector) is ISortableIndexField sortable
				? sortable.Sort(descending)
				: throw NotSortable(keySelector);
	}

	public Document ToDocument(TEntity entity)
	{
		if (_idTerm is null) throw MissingId();
		var document = new Document();
		foreach (var field in _fields)
			field.Write(document, entity);
		document.Add(new StoredField(IndexFieldNames.Source, SourceSerializer.Serialize(entity)));
		return document;
	}

	public TEntity FromDocument(Document document)
	{
		var source = document.GetBinaryValue(IndexFieldNames.Source)
			?? throw new InvalidOperationException($"Document has no '{IndexFieldNames.Source}' field.");
		return SourceSerializer.Deserialize<TEntity>(source.Bytes.AsSpan(source.Offset, source.Length))
			?? throw new InvalidOperationException($"Document source of '{IndexName}' is empty.");
	}

	protected IdIndexField<TEntity, int> MapId(Expression<Func<TEntity, int>> selector)
		=> RegisterId(selector, new IdIndexField<TEntity, int>(
			selector.Compile(),
			key => key.ToString(CultureInfo.InvariantCulture),
			key => new NumericDocValuesField(IndexFieldNames.Id, key),
			SortFieldType.INT32));

	protected IdIndexField<TEntity, Guid> MapId(Expression<Func<TEntity, Guid>> selector)
		=> RegisterId(selector, new IdIndexField<TEntity, Guid>(
			selector.Compile(),
			key => key.ToString("D"),
			key => new SortedDocValuesField(IndexFieldNames.Id, new BytesRef(key.ToString("D"))),
			SortFieldType.STRING));

	protected KeywordIndexField<TEntity> MapKeyword(
		Expression<Func<TEntity, string?>> selector,
		string? name = null)
		=> Register(selector, new KeywordIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			Single(SelectorCompiler.Compile<TEntity, string>(selector)),
			isMultiValued: false));

	protected KeywordIndexField<TEntity> MapKeywords(
		Expression<Func<TEntity, IEnumerable<string>>> selector,
		string? name = null)
		=> Register(selector, new KeywordIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			Many(selector),
			isMultiValued: true));

	protected TextIndexField<TEntity> MapText(
		Expression<Func<TEntity, string?>> selector,
		Analyzer? indexAnalyzer = null,
		Analyzer? searchAnalyzer = null,
		string? name = null)
		=> Register(selector, new TextIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			Single(SelectorCompiler.Compile<TEntity, string>(selector)),
			isMultiValued: false,
			indexAnalyzer ?? CatalogueAnalyzers.Search,
			searchAnalyzer ?? CatalogueAnalyzers.Search));

	protected TextIndexField<TEntity> MapTexts(
		Expression<Func<TEntity, IEnumerable<string>>> selector,
		Analyzer? indexAnalyzer = null,
		Analyzer? searchAnalyzer = null,
		string? name = null)
		=> Register(selector, new TextIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			Many(selector),
			isMultiValued: true,
			indexAnalyzer ?? CatalogueAnalyzers.Search,
			searchAnalyzer ?? CatalogueAnalyzers.Search));

	protected Int32IndexField<TEntity> MapInt32(Expression<Func<TEntity, int>> selector, string? name = null)
		=> MapInt32Core(selector, name);

	protected Int32IndexField<TEntity> MapInt32(Expression<Func<TEntity, int?>> selector, string? name = null)
		=> MapInt32Core(selector, name);

	protected Int64IndexField<TEntity> MapInt64(Expression<Func<TEntity, long>> selector, string? name = null)
		=> MapInt64Core(selector, name);

	protected Int64IndexField<TEntity> MapInt64(Expression<Func<TEntity, long?>> selector, string? name = null)
		=> MapInt64Core(selector, name);

	protected DoubleIndexField<TEntity> MapDouble(Expression<Func<TEntity, double>> selector, string? name = null)
		=> MapDoubleCore(selector, name);

	protected DoubleIndexField<TEntity> MapDouble(Expression<Func<TEntity, double?>> selector, string? name = null)
		=> MapDoubleCore(selector, name);

	protected DoubleIndexField<TEntity> MapDouble(Expression<Func<TEntity, decimal>> selector, string? name = null)
		=> MapDoubleCore(selector, name);

	protected DoubleIndexField<TEntity> MapDouble(
		Expression<Func<TEntity, decimal?>> selector,
		string? name = null)
		=> MapDoubleCore(selector, name);

	protected DateIndexField<TEntity> MapDate(Expression<Func<TEntity, DateTime>> selector, string? name = null)
		=> MapDateCore(selector, name);

	protected DateIndexField<TEntity> MapDate(Expression<Func<TEntity, DateTime?>> selector, string? name = null)
		=> MapDateCore(selector, name);

	protected KeyedIndexField<TEntity, TItem, TKey> MapKeyed<TItem, TKey>(
		Expression<Func<TEntity, IEnumerable<TItem>>> items,
		Func<TItem, TKey> key,
		string? name = null) where TKey : notnull
	{
		var getter = items.Compile();
		return Register(items, new KeyedIndexField<TEntity, TItem, TKey>(
			name ?? SelectorPath.GetName(items),
			// ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
			entity => getter(entity) ?? [],
			key));
	}

	private Int32IndexField<TEntity> MapInt32Core(LambdaExpression selector, string? name)
		=> Register(selector, new Int32IndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			SelectorCompiler.Compile<TEntity, int>(selector)));

	private Int64IndexField<TEntity> MapInt64Core(LambdaExpression selector, string? name)
		=> Register(selector, new Int64IndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			SelectorCompiler.Compile<TEntity, long>(selector)));

	private DoubleIndexField<TEntity> MapDoubleCore(LambdaExpression selector, string? name)
		=> Register(selector, new DoubleIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			SelectorCompiler.Compile<TEntity, double>(selector)));

	private DateIndexField<TEntity> MapDateCore(LambdaExpression selector, string? name)
		=> Register(selector, new DateIndexField<TEntity>(
			name ?? SelectorPath.GetName(selector),
			SelectorCompiler.Compile<TEntity, DateTime>(selector)));

	private IdIndexField<TEntity, TKey> RegisterId<TKey>(LambdaExpression selector, IdIndexField<TEntity, TKey> field)
		where TKey : notnull
	{
		if (_idTerm is not null)
			throw new InvalidOperationException($"Index schema '{GetType().Name}' already has an id field.");
		_idTerm = field.TermOf;
		_id = field;
		return Register(selector, field);
	}

	private TField Register<TField>(LambdaExpression selector, TField field) where TField : IndexField<TEntity>
	{
		if (!_names.Add(field.Name))
			throw new InvalidOperationException(
				$"Index schema '{GetType().Name}' already has a field named '{field.Name}'.");
		_fields.Add(field);
		if (SelectorPath.TryGetName(selector) is { } source)
			_fieldsBySource[source] = field;
		return field;
	}

	private IndexField<TEntity> FindBySource(string path, LambdaExpression keySelector)
		=> _fieldsBySource.GetValueOrDefault(path) ?? throw NotSortable(keySelector);

	private ArgumentException NotSortable(LambdaExpression keySelector)
		=> new($"Sort selector '{keySelector}' does not match a sortable field of index '{IndexName}'.");

	private Analyzer BuildAnalyzer()
	{
		var analyzers = new Dictionary<string, Analyzer>();
		foreach (var field in _fields)
			field.CollectAnalyzers(analyzers);
		return new PerFieldAnalyzerWrapper(CatalogueAnalyzers.Search, analyzers);
	}

	private InvalidOperationException MissingId()
		=> new($"Index schema '{GetType().Name}' has no id field.");

	private static Func<TEntity, IEnumerable<string>> Single(ValueGetter<TEntity, string> getter)
		=> entity => getter(entity, out var value) ? [value] : [];

	private static Func<TEntity, IEnumerable<string>> Many(Expression<Func<TEntity, IEnumerable<string>>> selector)
	{
		var getter = selector.Compile();
		// ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
		return entity => getter(entity) ?? [];
	}
}
