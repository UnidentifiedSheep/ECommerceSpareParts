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
				new Producer { Id = 2, Name = "Bosch" }
			],
			Token);
		_indexes.Sync();
	}

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Theory]
	[InlineData("filt", 1)]
	[InlineData("АНН", 1)]
	[InlineData("osch", 2)]
	public async Task Search_MatchesNameAndAliasSubstrings(string query, int expected)
		=> (await _indexes.Producers.Search(query, new Pagination(0, 20), Token))
			.Select(producer => producer.Id)
			.Should()
			.Equal(expected);

	[Fact]
	public async Task Search_WithEmptyQuery_ReturnsNothing()
		=> (await _indexes.Producers.Search(" ", new Pagination(0, 20), Token)).Should().BeEmpty();
}
