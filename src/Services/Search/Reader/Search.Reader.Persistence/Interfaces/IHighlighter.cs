using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Interfaces;

internal interface IHighlighter
{
	string? Keyword(string value, HighlightQuery query);

	string? Text(string value, HighlightQuery query);
}
