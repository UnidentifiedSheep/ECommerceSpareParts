using System.Diagnostics;
using System.Text.Json;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Store;
using Microsoft.Extensions.Logging;
using Search.Index;
using Search.Writer.Persistence.Interfaces;

namespace Search.Writer.Persistence.Indexing;

internal sealed class PreviousVersionReindexer<TEntity>(
	IndexSchema<TEntity> schema,
	ILogger<PreviousVersionReindexer<TEntity>> logger) : IIndexReindexer<TEntity> where TEntity : class
{
	private const double RamBufferSizeMb = 1024;
	private const int ProgressInterval = 100_000;

	// ReSharper disable once StaticMemberInGenericType
	private static readonly ISet<string> SourceField = new HashSet<string> { IndexFieldNames.Source };

	public long Reindex(IndexWriter target, string previousDirectory, CancellationToken cancellationToken)
	{
		var stopwatch = Stopwatch.StartNew();
		var config = target.Config;
		var ramBuffer = config.RAMBufferSizeMB;
		config.RAMBufferSizeMB = RamBufferSizeMb;
		try
		{
			using var directory = FSDirectory.Open(new DirectoryInfo(previousDirectory));
			using var reader = DirectoryReader.Open(directory);
			logger.LogInformation(
				"Reindexing {IndexName} from {PreviousDirectory}: {Documents} documents.",
				schema.VersionedName,
				previousDirectory,
				reader.NumDocs);

			long copied = 0;
			long skipped = 0;
			foreach (var leaf in reader.Leaves)
			{
				var segment = leaf.AtomicReader;
				var liveDocs = segment.LiveDocs;
				for (var doc = 0; doc < segment.MaxDoc; doc++)
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (liveDocs is not null && !liveDocs.Get(doc)) continue;

					if (TryConvert(segment.Document(doc, SourceField), leaf.DocBase + doc) is { } document)
					{
						target.AddDocument(document);
						copied++;
					}
					else
						skipped++;

					if ((copied + skipped) % ProgressInterval == 0)
						logger.LogInformation(
							"Reindexing {IndexName}: {Processed} of {Documents} documents processed.",
							schema.VersionedName,
							copied + skipped,
							reader.NumDocs);
				}
			}

			logger.LogInformation(
				"Reindexed {IndexName}: {Copied} documents copied, {Skipped} skipped in {Elapsed}.",
				schema.VersionedName,
				copied,
				skipped,
				stopwatch.Elapsed);
			return copied;
		}
		finally
		{
			config.RAMBufferSizeMB = ramBuffer;
		}
	}

	private Document? TryConvert(Document previous, int doc)
	{
		try
		{
			return schema.ToDocument(schema.FromDocument(previous));
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException or ArgumentException)
		{
			logger.LogWarning(
				exception,
				"Skipping document {Doc} while reindexing {IndexName}.",
				doc,
				schema.VersionedName);
			return null;
		}
	}
}
