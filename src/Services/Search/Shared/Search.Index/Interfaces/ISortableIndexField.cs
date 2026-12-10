using Lucene.Net.Search;

namespace Search.Index.Interfaces;

public interface ISortableIndexField
{
	SortField Sort(bool descending);
}
