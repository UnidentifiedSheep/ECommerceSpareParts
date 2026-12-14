using Extensions;
using FluentAssertions;
using Lucene.Net.Search;
using Lucene.Net.Util;
using Search.Entities;
using Search.Enums;
using Search.Index.Fields;
using Search.Index.Schemas;

namespace Search.Index.Tests;

public class ProductIndexSchemaTests
{
	private static readonly ProductIndexSchema Schema = new();

	[Fact]
	public void FieldNames_AreDerivedFromSelectors()
		=> Schema.Fields.Select(field => field.Name)
			.Should()
			.Contain([
				IndexFieldNames.Id,
				"normalizedSku",
				"name",
				"producerId",
				"productGroupId",
				"readinessStatus",
				"productUpdatedAt",
				"stock",
				"stocks",
				"characteristics",
				"dimensions.lengthM",
				"dimensions.widthM",
				"dimensions.heightM",
				"dimensions.volumeM3",
				"weight.weightKg"
			]);

	[Fact]
	public void SubfieldNames_FollowParent()
	{
		Schema.NormalizedSku.Prefix.Name.Should().Be("normalizedSku.prefix");
		Schema.NormalizedSku.Contains.Name.Should().Be("normalizedSku.contains");
		Schema.Name.Keyword.Name.Should().Be("name.keyword");
		Schema.Characteristics[7].KeywordName.Should().Be("characteristics.7");
		Schema.Characteristics[7].NumberName.Should().Be("characteristics.7.num");
		Schema.Stocks["MSK"].NumberName.Should().Be("stocks.MSK");
		Schema.Characteristics.SummaryName.Should().Be("characteristics._summary");
		Schema.Characteristics.ValuesName.Should().Be("characteristics._values");
	}

	[Fact]
	public void ToDocument_SkipsMissingNestedValues()
	{
		var document = Schema.ToDocument(CreateProduct(1));

		document.GetField(Schema.Length.Name).Should().BeNull();
		document.GetField(Schema.Weight.Name).Should().BeNull();
		document.GetField(Schema.ProductGroupId.Name).Should().BeNull();
	}

	[Fact]
	public void FromDocument_RestoresSource()
	{
		var product = CreateProduct(
			1,
			dimensions: new ProductDimensions { LengthM = 1.5m, Length = 150 },
			characteristics: [new ProductCharacteristic(3, "red", 2.5m)],
			stocks: new Dictionary<string, int> { ["MSK"] = 4 },
			updatedAt: new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));

		Schema.FromDocument(Schema.ToDocument(product)).Should().BeEquivalentTo(product);
	}

	[Fact]
	public void NormalizedSku_MatchesExactPrefixAndContains()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, normalizedSku: "OC90"),
			CreateProduct(2, normalizedSku: "w71275"),
			CreateProduct(3, normalizedSku: "hu7008z"));

		Ids(index.Search(new TermQuery(Schema.NormalizedSku.Term("OC90")))).Should().Equal(1);
		Ids(index.Search(Match(Schema.NormalizedSku.Prefix, "W712"))).Should().Equal(2);
		Ids(index.Search(Match(Schema.NormalizedSku.Contains, "7008"))).Should().Equal(3);
		Ids(index.Search(Match(Schema.NormalizedSku.Prefix, "7008"))).Should().BeEmpty();
	}

	[Fact]
	public void Name_MatchesTokensAndLowercasedKeyword()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, name: "Фильтр масляный"),
			CreateProduct(2, name: "Фильтр воздушный"));

		Ids(index.Search(Match(Schema.Name, "МАСЛЯНЫЙ"))).Should().Equal(1);
		Ids(index.Search(new TermQuery(Schema.Name.Keyword.Term("ФИЛЬТР ВОЗДУШНЫЙ")))).Should().Equal(2);
		Ids(index.Search(new PrefixQuery(Schema.Name.Keyword.Term("фильтр")))).Should().BeEquivalentTo([1, 2]);
	}

	[Fact]
	public void NumericFilters_UseIndexedTypes()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, producerId: 10, groupId: 5, dimensions: new ProductDimensions { LengthM = 0.5m }),
			CreateProduct(2, producerId: 20, dimensions: new ProductDimensions { LengthM = 2m }),
			CreateProduct(3, producerId: 10, status: ProductReadinessStatus.Deleted));

		Ids(index.Search(Schema.ProducerId.Equal(10))).Should().BeEquivalentTo([1, 3]);
		Ids(index.Search(Schema.ProductGroupId.Equal(5))).Should().Equal(1);
		Ids(index.Search(Schema.Length.Range(1, null))).Should().Equal(2);
		Ids(index.Search(Schema.ReadinessStatus.Equal((int)ProductReadinessStatus.Deleted))).Should().Equal(3);
	}

	[Fact]
	public void ProductUpdatedAt_FiltersByUtcRange()
	{
		var cutoff = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, updatedAt: cutoff.AddDays(-1)),
			CreateProduct(2, updatedAt: cutoff.AddDays(1)),
			CreateProduct(3));

		Ids(index.Search(Schema.ProductUpdatedAt.Range(null, cutoff))).Should().Equal(1);
	}

	[Fact]
	public void Characteristics_FilterByValueRangeAndExistence()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, characteristics: [new ProductCharacteristic(7, "red", 10m)]),
			CreateProduct(2, characteristics: [new ProductCharacteristic(7, "blue", 30m)]),
			CreateProduct(3, characteristics: [new ProductCharacteristic(8, "red", null)]));

		var color = Schema.Characteristics[7];
		Ids(index.Search(new TermQuery(color.Term("red".ToNormalized())))).Should().Equal(1);
		Ids(index.Search(color.Range(20, null))).Should().Equal(2);
		Ids(index.Search(color.Exists())).Should().BeEquivalentTo([1, 2]);
		Ids(index.Search(new BooleanQuery
			{
				{ new MatchAllDocsQuery(), Occur.MUST },
				{ color.Exists(), Occur.MUST_NOT }
			}))
			.Should()
			.Equal(3);
	}

	[Fact]
	public void Sorting_PutsMissingValuesLastAndHonoursExplicitMissing()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, stock: 5, stocks: new Dictionary<string, int> { ["MSK"] = 5 }),
			CreateProduct(2),
			CreateProduct(3, stock: 9, stocks: new Dictionary<string, int> { ["MSK"] = 1, ["SPB"] = 8 }));

		Ids(index.Search(new MatchAllDocsQuery(), new Sort(Schema.Stock.Sort()))).Should().Equal(1, 3, 2);
		Ids(index.Search(new MatchAllDocsQuery(), new Sort(Schema.Stock.Sort(descending: true))))
			.Should()
			.Equal(3, 1, 2);
		Ids(index.Search(new MatchAllDocsQuery(), new Sort(Schema.Stocks["MSK"].Sort(true, missing: 0))))
			.Should()
			.Equal(1, 3, 2);
		Ids(index.Search(new MatchAllDocsQuery(), new Sort(Schema.NormalizedSku.Sort(), Schema.Id.Sort())))
			.Should()
			.Equal(1, 2, 3);
	}

	[Fact]
	public void Upsert_ReplacesDocumentById()
	{
		using var index = new InMemoryIndex<Product>(Schema, CreateProduct(1, name: "старое"));
		index.Upsert(CreateProduct(1, name: "новое"));

		index.Search(new MatchAllDocsQuery()).Should().ContainSingle().Which.Name.Should().Be("новое");
	}

	private static BooleanQuery Match(Fields.TextIndexField<Product> field, string text)
	{
		var query = new BooleanQuery();
		foreach (var token in field.Analyze(text))
			query.Add(new TermQuery(field.Term(token)), Occur.MUST);
		return query;
	}

	private static int[] Ids(IEnumerable<Product> products) => products.Select(product => product.Id).ToArray();

	[Fact]
	public void CharacteristicsSummary_ContainsDistinctKeysWithNumbers()
	{
		var document = Schema.ToDocument(
			CreateProduct(
				1,
				characteristics:
				[
					new ProductCharacteristic(7, "red", 2.5m),
					new ProductCharacteristic(300, "steel", null),
					new ProductCharacteristic(7, "blue", 9m)
				]));

		var summary = document.GetBinaryValue(Schema.Characteristics.SummaryName);

		ReadSummary(summary.Bytes.AsSpan(summary.Offset, summary.Length))
			.Should()
			.Equal((7, 2.5), (300, null));
	}

	[Fact]
	public void CharacteristicsSummary_IsAbsentWithoutCharacteristics()
		=> Schema.ToDocument(CreateProduct(1))
			.GetField(Schema.Characteristics.SummaryName)
			.Should()
			.BeNull();

	[Fact]
	public void CharacteristicsSummary_IsReadableFromIndex()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, characteristics: [new ProductCharacteristic(7, "red", 10m)]),
			CreateProduct(2),
			CreateProduct(3, characteristics: [new ProductCharacteristic(9, "steel", null)]));

		var summaries = index.Read(reader =>
		{
			var result = new Dictionary<int, List<(int, double?)>>();
			var scratch = new BytesRef();
			foreach (var leaf in reader.Leaves)
			{
				var values = leaf.AtomicReader.GetBinaryDocValues(Schema.Characteristics.SummaryName);
				var ids = leaf.AtomicReader.GetNumericDocValues(IndexFieldNames.Id);
				for (var doc = 0; doc < leaf.AtomicReader.MaxDoc; doc++)
				{
					values.Get(doc, scratch);
					result[(int)ids.Get(doc)] = ReadSummary(scratch.Bytes.AsSpan(scratch.Offset, scratch.Length));
				}
			}

			return result;
		});

		summaries[1].Should().Equal((7, 10.0));
		summaries[2].Should().BeEmpty();
		summaries[3].Should().Equal((9, null));
	}

	[Fact]
	public void CharacteristicValues_AreGroupedByKeyInIndex()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(
				1,
				characteristics: [new ProductCharacteristic(7, "red", null), new ProductCharacteristic(70, "steel", null)]),
			CreateProduct(2, characteristics: [new ProductCharacteristic(7, "blue", null)]));

		var values = index.Read(reader =>
		{
			var result = new List<string>();
			var field = Schema.Characteristics;
			var scratch = new BytesRef();
			foreach (var leaf in reader.Leaves)
			{
				var docValues = leaf.AtomicReader.GetSortedSetDocValues(field.ValuesName);
				var from = docValues.LookupTerm(field.ValuesFrom(7));
				var to = docValues.LookupTerm(field.ValuesTo(7));
				for (var ord = from < 0 ? -from - 1 : from; ord < (to < 0 ? -to - 1 : to); ord++)
				{
					docValues.LookupOrd(ord, scratch);
					result.Add(field.ValueOf(scratch).Display);
				}
			}

			return result;
		});

		values.Should().BeEquivalentTo("red", "blue");
	}

	[Fact]
	public void CharacteristicKeyword_IsNormalized()
	{
		using var index = new InMemoryIndex<Product>(
			Schema,
			CreateProduct(1, characteristics: [new ProductCharacteristic(7, " м10 ", null)]),
			CreateProduct(2, characteristics: [new ProductCharacteristic(7, "M 10", null)]));

		Ids(index.Search(new TermQuery(Schema.Characteristics[7].Term("M10")))).Should().Equal(1);
	}

	private static Product CreateProduct(
		int id,
		string? normalizedSku = null,
		string name = "товар",
		int producerId = 1,
		int? groupId = null,
		ProductReadinessStatus status = ProductReadinessStatus.Ready,
		ProductDimensions? dimensions = null,
		IReadOnlyList<ProductCharacteristic>? characteristics = null,
		long? stock = null,
		Dictionary<string, int>? stocks = null,
		DateTime? updatedAt = null)
		=> new()
		{
			Id = id,
			Sku = normalizedSku ?? $"sku-{id}",
			NormalizedSku = normalizedSku ?? $"sku{id}",
			Name = name,
			ProducerId = producerId,
			ProductGroupId = groupId,
			Indicator = null,
			ReadinessStatus = status,
			Dimensions = dimensions,
			Characteristics = characteristics ?? [],
			Stock = stock,
			Stocks = stocks ?? new Dictionary<string, int>(),
			ProductUpdatedAt = updatedAt
		};

	private static List<(int Key, double? Number)> ReadSummary(ReadOnlySpan<byte> summary)
	{
		var result = new List<(int, double?)>();
		var reader = KeyedSummaryCodec.Read(summary);
		while (reader.TryRead(out var key, out var number))
			result.Add((key, number));
		return result;
	}
}
