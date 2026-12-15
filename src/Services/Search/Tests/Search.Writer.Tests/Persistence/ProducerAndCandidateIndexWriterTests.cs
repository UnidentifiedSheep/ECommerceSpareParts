using FluentAssertions;
using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Persistence.Writers;

namespace Search.Writer.Tests.Persistence;

public sealed class ProducerAndCandidateIndexWriterTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Producers_AreAppliedByTimeAndDeleted()
	{
		var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
		var schema = new ProducerIndexSchema();
		await using var index = await TestIndex<Producer>.Start(schema);
		var writer = new ProducerIndexWriter(index.Host, schema);

		await writer.Apply(
			[
				new Producer { Id = 1, Name = "Mann", UpdatedAt = now },
				new Producer { Id = 2, Name = "Bosch", UpdatedAt = now }
			],
			Token);
		await writer.Apply([new Producer { Id = 1, Name = "Mann-Filter", UpdatedAt = now.AddSeconds(1) }], Token);
		await writer.Apply([new Producer { Id = 1, Name = "Stale", UpdatedAt = now }], Token);
		await writer.Delete([2], Token);

		index.ReadCommitted().Should().ContainSingle().Which.Name.Should().Be("Mann-Filter");
	}

	[Fact]
	public async Task Producers_WithinOneBatch_LatestUpdatePerIdWins()
	{
		var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
		var schema = new ProducerIndexSchema();
		await using var index = await TestIndex<Producer>.Start(schema);
		var writer = new ProducerIndexWriter(index.Host, schema);

		await writer.Apply(
			[
				new Producer { Id = 1, Name = "Second", UpdatedAt = now.AddSeconds(1), Aliases = [new ProducerAlias { Alias = "S" }] },
				new Producer { Id = 1, Name = "First", UpdatedAt = now }
			],
			Token);

		var producer = index.ReadCommitted().Should().ContainSingle().Subject;
		producer.Name.Should().Be("Second");
		producer.Aliases.Select(alias => alias.Alias).Should().Equal("S");
	}

	[Fact]
	public async Task Candidates_AreUpsertedAndDeleted()
	{
		var schema = new CatalogueCandidateIndexSchema();
		await using var index = await TestIndex<CatalogueCandidate>.Start(schema);
		var writer = new CatalogueCandidateIndexWriter(index.Host, schema);
		var kept = Candidate();
		var removed = Candidate();

		await writer.Upsert([kept, removed], Token);
		await writer.Delete([removed.Id], Token);

		index.ReadCommitted().Should().ContainSingle().Which.Id.Should().Be(kept.Id);
	}

	private static CatalogueCandidate Candidate()
		=> new()
		{
			Id = Guid.NewGuid(),
			Sku = "SKU",
			NormalizedSku = "sku",
			ProducerId = 1,
			MappedProductId = null,
			Names = ["Фильтр"]
		};
}
