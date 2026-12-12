using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Interfaces;

internal interface IEntityHighlighter<in TEntity>
{
	IReadOnlyDictionary<string, IReadOnlyCollection<string>>? Highlight(TEntity entity, HighlightQuery query);
}
