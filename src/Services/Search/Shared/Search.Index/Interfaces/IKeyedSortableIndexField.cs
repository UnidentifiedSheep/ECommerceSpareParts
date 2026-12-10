using Lucene.Net.Search;

namespace Search.Index.Interfaces;

public interface IKeyedSortableIndexField
{
	SortField Sort(object key, bool descending);
}
