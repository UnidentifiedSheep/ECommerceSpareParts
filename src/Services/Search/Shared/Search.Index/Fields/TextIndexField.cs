using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;
using Lucene.Net.Documents;
using Lucene.Net.Index;

namespace Search.Index.Fields;

public sealed class TextIndexField<TEntity> : IndexField<TEntity>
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

	internal override void Write(Document document, TEntity entity)
	{
		foreach (var value in _values(entity))
			if (value is not null)
				document.Add(new TextField(Name, value, Field.Store.NO));

		_keyword?.Write(document, entity);
	}

	internal override void CollectAnalyzers(IDictionary<string, Analyzer> analyzers)
	{
		analyzers[Name] = IndexAnalyzer;
		_keyword?.CollectAnalyzers(analyzers);
	}
}
