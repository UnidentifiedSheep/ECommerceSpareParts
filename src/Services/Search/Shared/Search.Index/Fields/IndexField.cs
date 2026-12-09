using Lucene.Net.Analysis;
using Lucene.Net.Documents;

namespace Search.Index.Fields;

public abstract class IndexField<TEntity>
{
	private protected IndexField(string name) => Name = name;

	public string Name { get; }

	internal abstract void Write(Document document, TEntity entity);

	internal virtual void CollectAnalyzers(IDictionary<string, Analyzer> analyzers)
	{
	}

	private protected InvalidOperationException NotConfigured(string feature)
		=> new($"Index field '{Name}' is not configured with {feature}.");
}
