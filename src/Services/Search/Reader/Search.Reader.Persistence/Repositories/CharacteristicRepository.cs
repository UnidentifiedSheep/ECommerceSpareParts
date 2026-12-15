using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Entities;
using Search.Reader.Application.Interfaces;
using Search.Reader.Persistence.Indexing;

namespace Search.Reader.Persistence.Repositories;

internal sealed class CharacteristicRepository(ReplicaIndex<Characteristic> index) : ICharacteristicRepository
{
	private static readonly IReadOnlyDictionary<int, Characteristic> Empty = new Dictionary<int, Characteristic>();

	private CachedCharacteristics? _cached;

	public IReadOnlyDictionary<int, Characteristic> GetAll()
	{
		if (!index.IsReady)
			return Empty;

		return index.Search(searcher =>
		{
			var version = searcher.IndexReader is DirectoryReader reader ? reader.Version : -1;
			if (Volatile.Read(ref _cached) is { } cached && cached.Version == version)
				return cached.Characteristics;

			var characteristics = Load(searcher);
			Volatile.Write(ref _cached, new CachedCharacteristics(version, characteristics));
			return characteristics;
		});
	}

	private Dictionary<int, Characteristic> Load(IndexSearcher searcher)
	{
		var characteristics = new Dictionary<int, Characteristic>();
		foreach (var leaf in searcher.IndexReader.Leaves)
		{
			var liveDocs = leaf.AtomicReader.LiveDocs;
			for (var doc = 0; doc < leaf.AtomicReader.MaxDoc; doc++)
			{
				if (liveDocs is not null && !liveDocs.Get(doc)) continue;
				var characteristic = index.Load(searcher, leaf.DocBase + doc);
				characteristics[characteristic.Id] = characteristic;
			}
		}

		return characteristics;
	}

	private sealed record CachedCharacteristics(long Version, IReadOnlyDictionary<int, Characteristic> Characteristics);
}
