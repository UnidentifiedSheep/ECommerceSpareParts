using Lucene.Net.Analysis;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;

namespace Search.Index.Fields;

public abstract class IndexField<TEntity>
{
	private protected IndexField(string name) => Name = name;

	public string Name { get; }

	private protected bool TracksExistence { get; set; }

	private protected bool IsSortable { get; set; }

	public Query Exists()
	{
		if (!TracksExistence) throw NotConfigured("existence tracking");
		return new TermQuery(new Term(IndexFieldNames.Exists, Name));
	}

	internal void Write(Document document, TEntity entity)
	{
		if (WriteValues(document, entity) && TracksExistence)
			document.Add(new StringField(IndexFieldNames.Exists, Name, Field.Store.NO));
	}

	internal virtual void CollectAnalyzers(IDictionary<string, Analyzer> analyzers)
	{
	}

	private protected abstract bool WriteValues(Document document, TEntity entity);

	private protected void EnsureSortable()
	{
		if (!IsSortable) throw NotConfigured("sorting");
	}

	private protected InvalidOperationException NotConfigured(string feature)
		=> new($"Index field '{Name}' is not configured with {feature}.");
}
