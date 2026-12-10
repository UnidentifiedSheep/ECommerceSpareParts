using FluentAssertions;
using Search.Entities;
using Search.Index.Schemas;
using Search.Writer.Persistence.Writers;

namespace Search.Writer.Tests.Persistence;

public sealed class ProducerAndCandidateIndexWriterTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Producers_AreUpsertedAndDeleted()
	{
		var schema = new ProducerIndexSchema();
		await using var index = await TestIndex<Producer>.Start(schema);
		var writer = new ProducerIndexWriter(index.Host, schema);

		await writer.Upsert([new Producer { Id = 1, Name = "Mann" }, new Producer { Id = 2, Name = "Bosch" }], Token);
		await writer.Upsert([new Producer { Id = 1, Name = "Mann-Filter" }], Token);
		await writer.Delete([2], Token);

		index.ReadCommitted().Should().ContainSingle().Which.Name.Should().Be("Mann-Filter");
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
