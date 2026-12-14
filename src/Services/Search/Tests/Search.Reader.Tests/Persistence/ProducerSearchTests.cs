using Application.Common.Models;
using FluentAssertions;
using Search.Entities;

namespace Search.Reader.Tests.Persistence;

public sealed class ProducerSearchTests : IAsyncLifetime
{
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await _indexes.InitializeAsync();
		await _indexes.ProducerWriter.Upsert(
			[
				new Producer { Id = 1, Name = "Mann-Filter", Aliases = [new ProducerAlias { Alias = "Манн" }] },
				new Producer { Id = 2, Name = "Bosch" },
				new Producer { Id = 3, Name = "ate" }
			],
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Theory]
	[InlineData("filt", 1)]
	[InlineData("АНН", 1)]
	[InlineData("osch", 2)]
	[InlineData("bo", 2)]
	[InlineData("МА", 1)]
	public void Search_MatchesNameAndAliasSubstrings(string query, int expected)
		=> (_indexes.Producers.Search(query, new Pagination(0, 20)))
			.Select(producer => producer.Id)
			.Should()
			.Equal(expected);

	[Theory]
	[InlineData("b", 2)]
	[InlineData("B", 2)]
	[InlineData(" a ", 3)]
	[InlineData("m", 1)]
	public void Search_WithSingleCharacter_MatchesNameStart(string query, int expected)
		=> _indexes.Producers.Search(query, new Pagination(0, 20))
			.Select(producer => producer.Id)
			.Should()
			.Equal(expected);

	[Fact]
	public void Search_WithSingleCharacter_WithoutMatches_IsEmpty()
		=> _indexes.Producers.Search("z", new Pagination(0, 20)).Should().BeEmpty();

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData(" ")]
	public void Search_WithEmptyQuery_ReturnsAllByNameIgnoringCase(string? query)
		=> _indexes.Producers.Search(query, new Pagination(0, 20))
			.Select(producer => producer.Id)
			.Should()
			.Equal(3, 2, 1);

	[Fact]
	public void Search_WithEmptyQuery_IsPaginated()
		=> _indexes.Producers.Search(null, new Pagination(1, 2))
			.Select(producer => producer.Id)
			.Should()
			.Equal(1);
}
