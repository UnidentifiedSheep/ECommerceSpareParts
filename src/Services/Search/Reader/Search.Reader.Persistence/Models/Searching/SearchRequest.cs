using Application.Common.Models;
using Lucene.Net.Search;
using Search.Reader.Persistence.Models.Highlighting;

namespace Search.Reader.Persistence.Models.Searching;

internal sealed record SearchRequest(Query Query, Sort Sort, Pagination Pagination, HighlightQuery? Highlight = null);
