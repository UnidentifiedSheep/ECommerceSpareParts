using FluentAssertions;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Lucene.Net.Util;
using Microsoft.Extensions.Logging.Abstractions;
using Search.Index;
using Search.Index.Analysis;
using Search.Writer.Persistence.Indexing;

namespace Search.Writer.Tests.Persistence.Reindexing;

public sealed class PreviousVersionReindexerTests : IDisposable
{
	private static readonly ReindexTestSchema Previous = new(1, indexTag: false);
	private static readonly ReindexTestSchema Current = new(2, indexTag: true);

	private readonly string _root = Path.Combine(Path.GetTempPath(), $"reindexer-tests-{Guid.NewGuid():N}");
	private readonly RAMDirectory _target = new();

	[Fact]
	public void Reindex_CopiesLiveDocumentsUsingCurrentSchema()
	{
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(2), ReindexTestSchema.Entity(3)], 2);

		using var writer = TargetWriter();
		var copied = Reindexer().Reindex(writer, PreviousDirectory, CancellationToken.None);
		writer.Commit();

		copied.Should().Be(2);
		using var reader = DirectoryReader.Open(_target);
		var searcher = new IndexSearcher(reader);
		searcher.Search(new MatchAllDocsQuery(), 10).TotalHits.Should().Be(2);
		searcher.Search(new TermQuery(Current.Tag!.Term("tag-3")), 10).TotalHits.Should().Be(1);
	}

	[Fact]
	public void Reindex_SkipsBrokenDocuments()
	{
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(1)]);
		using (var directory = FSDirectory.Open(new DirectoryInfo(PreviousDirectory)))
		using (var broken = new IndexWriter(directory, new IndexWriterConfig(CatalogueAnalyzers.Version, Previous.Analyzer)))
		{
			broken.AddDocument(new Document { new StoredField(IndexFieldNames.Source, new BytesRef("{not json"u8.ToArray())) });
			broken.Commit();
		}

		using var writer = TargetWriter();
		var copied = Reindexer().Reindex(writer, PreviousDirectory, CancellationToken.None);

		copied.Should().Be(1);
	}

	[Fact]
	public void Reindex_RestoresRamBuffer()
	{
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(1)]);
		using var writer = TargetWriter();
		var ramBuffer = writer.Config.RAMBufferSizeMB;

		Reindexer().Reindex(writer, PreviousDirectory, CancellationToken.None);

		writer.Config.RAMBufferSizeMB.Should().Be(ramBuffer);
	}

	[Fact]
	public void Reindex_CopiesLiveDocumentsFromEverySegment()
	{
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(2)]);
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(3), ReindexTestSchema.Entity(4)], 3);
		using (var directory = FSDirectory.Open(new DirectoryInfo(PreviousDirectory)))
		using (var previous = DirectoryReader.Open(directory))
			previous.Leaves.Count.Should().BeGreaterThan(1);

		using var writer = TargetWriter();
		Reindexer().Reindex(writer, PreviousDirectory, CancellationToken.None);
		writer.Commit();

		using var reader = DirectoryReader.Open(_target);
		Enumerable.Range(0, reader.MaxDoc)
			.Select(doc => Current.FromDocument(reader.Document(doc)).Id)
			.Should()
			.BeEquivalentTo([1, 2, 4]);
	}

	[Fact]
	public void Reindex_RestoresRamBufferOnFailure()
	{
		using var writer = TargetWriter();
		var ramBuffer = writer.Config.RAMBufferSizeMB;

		var act = () => Reindexer().Reindex(writer, Path.Combine(_root, "missing"), CancellationToken.None);

		act.Should().Throw<Exception>();
		writer.Config.RAMBufferSizeMB.Should().Be(ramBuffer);
	}

	[Fact]
	public void Reindex_StopsWhenCancelled()
	{
		Previous.WriteIndex(_root, [ReindexTestSchema.Entity(1)]);
		using var writer = TargetWriter();

		var act = () => Reindexer().Reindex(writer, PreviousDirectory, new CancellationToken(true));

		act.Should().Throw<OperationCanceledException>();
	}

	public void Dispose()
	{
		_target.Dispose();
		if (System.IO.Directory.Exists(_root))
			System.IO.Directory.Delete(_root, recursive: true);
	}

	private string PreviousDirectory => Path.Combine(_root, Previous.VersionedName);

	private IndexWriter TargetWriter() => new(_target, new IndexWriterConfig(CatalogueAnalyzers.Version, Current.Analyzer));

	private static PreviousVersionReindexer<ReindexTestEntity> Reindexer()
		=> new(Current, NullLogger<PreviousVersionReindexer<ReindexTestEntity>>.Instance);
}
