using Lucene.Net.Index;
using Lucene.Net.Store;
using Search.Index;
using Search.Index.Analysis;
using Search.Index.Fields;

namespace Search.Writer.Tests.Persistence.Reindexing;

internal sealed class ReindexTestSchema : IndexSchema<ReindexTestEntity>
{
	private readonly int _version;

	public ReindexTestSchema(int version, bool indexTag)
	{
		_version = version;
		MapId(entity => entity.Id);
		Name = MapKeyword(entity => entity.Name);
		if (indexTag)
			Tag = MapKeyword(entity => entity.Tag);
	}

	public override string IndexName => "reindex-test";

	public override int Version => _version;

	public KeywordIndexField<ReindexTestEntity> Name { get; }

	public KeywordIndexField<ReindexTestEntity>? Tag { get; }

	public void WriteIndex(string root, IEnumerable<ReindexTestEntity> entities, params int[] deletedIds)
	{
		using var directory = FSDirectory.Open(new DirectoryInfo(Path.Combine(root, VersionedName)));
		using var writer = new IndexWriter(directory, new IndexWriterConfig(CatalogueAnalyzers.Version, Analyzer));
		foreach (var entity in entities)
			writer.AddDocument(ToDocument(entity));
		foreach (var id in deletedIds)
			writer.DeleteDocuments(IdTerm(new ReindexTestEntity { Id = id, Name = string.Empty }));
		writer.Commit();
	}

	public static ReindexTestEntity Entity(int id, string? tag = null)
		=> new() { Id = id, Name = $"item-{id}", Tag = tag ?? $"tag-{id}" };
}
