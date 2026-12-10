using FluentAssertions;
using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;

namespace Search.Index.Tests;

public class ProducerIndexSchemaTests
{
	private static readonly ProducerIndexSchema Schema = new();

	[Fact]
	public void NameAndAliases_MatchSubstringsThroughNGrams()
	{
		using var index = new InMemoryIndex<Producer>(
			Schema,
			new Producer { Id = 1, Name = "Mann-Filter", Aliases = [new ProducerAlias { Alias = "Манн" }] },
			new Producer { Id = 2, Name = "Bosch" });

		Search(index, Schema.Name, "filt").Should().Equal(1);
		Search(index, Schema.Aliases, "АНН").Should().Equal(1);
		Search(index, Schema.Name, "osc").Should().Equal(2);
	}

	private static int[] Search(InMemoryIndex<Producer> index, Fields.TextIndexField<Producer> field, string text)
	{
		var query = new BooleanQuery();
		foreach (var token in field.Analyze(text))
			query.Add(new TermQuery(field.Term(token)), Occur.SHOULD);
		return index.Search(query).Select(producer => producer.Id).ToArray();
	}
}
