using FluentAssertions;
using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;

namespace Search.Index.Tests;

public class CatalogueCandidateIndexSchemaTests
{
	private static readonly CatalogueCandidateIndexSchema Schema = new();

	[Fact]
	public void MappedProductId_TracksExistence()
	{
		var mapped = CreateCandidate(10);
		var unmapped = CreateCandidate(null);
		using var index = new InMemoryIndex<CatalogueCandidate>(Schema, mapped, unmapped);

		index.Search(Schema.MappedProductId.Exists()).Should().ContainSingle().Which.Id.Should().Be(mapped.Id);
		index.Search(new BooleanQuery
			{
				{ new MatchAllDocsQuery(), Occur.MUST },
				{ Schema.MappedProductId.Exists(), Occur.MUST_NOT }
			})
			.Should()
			.ContainSingle()
			.Which.Id.Should()
			.Be(unmapped.Id);
	}

	[Fact]
	public void Names_AreSearchableByEachValue()
	{
		var candidate = CreateCandidate(null, ["Свеча зажигания", "Spark plug"]);
		using var index = new InMemoryIndex<CatalogueCandidate>(Schema, candidate, CreateCandidate(null));

		index.Search(new TermQuery(Schema.Names.Term("spark"))).Should().ContainSingle();
		index.Search(new TermQuery(Schema.Names.Keyword.Term("СВЕЧА ЗАЖИГАНИЯ"))).Should().ContainSingle();
	}

	[Fact]
	public void Id_SupportsLookupAndRoundTrip()
	{
		var candidate = CreateCandidate(5);
		using var index = new InMemoryIndex<CatalogueCandidate>(Schema, candidate, CreateCandidate(null));

		index.Search(new TermQuery(Schema.Id.Term(candidate.Id)))
			.Should()
			.ContainSingle()
			.Which.Should()
			.BeEquivalentTo(candidate);
	}

	private static CatalogueCandidate CreateCandidate(int? mappedProductId, IReadOnlyCollection<string>? names = null)
		=> new()
		{
			Id = Guid.NewGuid(),
			Sku = "SKU-1",
			NormalizedSku = "sku1",
			ProducerId = 1,
			MappedProductId = mappedProductId,
			Names = names ?? ["Фильтр"]
		};
}
