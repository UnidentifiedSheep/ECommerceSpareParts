using Lucene.Net.Index;
using Lucene.Net.Search;

namespace Search.Reader.Persistence.Execution;

internal sealed class IndexOrderCollector(int skip, int take) : ICollector
{
	private readonly List<int> _docs = new(take);
	private int _skipped;
	private int _docBase;

	public IReadOnlyList<int> Docs => _docs;

	public bool AcceptsDocsOutOfOrder => false;

	public void SetScorer(Scorer scorer)
	{
	}

	public void SetNextReader(AtomicReaderContext context)
	{
		if (_docs.Count >= take) throw new CollectionTerminatedException();
		_docBase = context.DocBase;
	}

	public void Collect(int doc)
	{
		if (_skipped < skip)
		{
			_skipped++;
			return;
		}

		_docs.Add(_docBase + doc);
		if (_docs.Count >= take) throw new CollectionTerminatedException();
	}
}
