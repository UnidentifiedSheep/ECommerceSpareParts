using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;
using Lucene.Net.Documents;
using Lucene.Net.Index;

namespace Search.Index.Fields;

public sealed class TextIndexField<TEntity> : IndexField<TEntity, TextIndexField<TEntity>>
{
	private readonly Func<TEntity, IEnumerable<string>> _values;
	private readonly bool _isMultiValued;
	private KeywordIndexField<TEntity>? _keyword;

	internal TextIndexField(
		string name,
		Func<TEntity, IEnumerable<string>> values,
		bool isMultiValued,
		Analyzer indexAnalyzer,
		Analyzer searchAnalyzer) : base(name)
	{
		_values = values;
		_isMultiValued = isMultiValued;
		IndexAnalyzer = indexAnalyzer;
		SearchAnalyzer = searchAnalyzer;
	}

	public Analyzer IndexAnalyzer { get; }

	public Analyzer SearchAnalyzer { get; }

	public KeywordIndexField<TEntity> Keyword => _keyword ?? throw NotConfigured("a keyword subfield");

	private protected override bool CanBeSortable => false;

	public TextIndexField<TEntity> WithKeyword(int ignoreAbove = 256)
	{
		_keyword = new KeywordIndexField<TEntity>($"{Name}.keyword", _values, _isMultiValued)
			.Lowercase()
			.IgnoreAbove(ignoreAbove);
		return this;
	}

	public IReadOnlyList<string> Analyze(string text)
	{
		var tokens = new List<string>();
		using var stream = SearchAnalyzer.GetTokenStream(Name, text);
		var term = stream.AddAttribute<ICharTermAttribute>();
		stream.Reset();
		while (stream.IncrementToken())
			tokens.Add(term.ToString());
		stream.End();
		return tokens;
	}

	public Term Term(string token) => new(Name, token);

	private protected override bool WriteValues(Document document, TEntity entity)
	{
		var written = false;
		foreach (var value in _values(entity))
		{
			if (value is null) continue;
			document.Add(new TextField(Name, value, Field.Store.NO));
			written = true;
		}

		_keyword?.Write(document, entity);
		return written;
	}

	internal override void CollectAnalyzers(IDictionary<string, Analyzer> analyzers)
	{
		analyzers[Name] = IndexAnalyzer;
		_keyword?.CollectAnalyzers(analyzers);
	}
}
