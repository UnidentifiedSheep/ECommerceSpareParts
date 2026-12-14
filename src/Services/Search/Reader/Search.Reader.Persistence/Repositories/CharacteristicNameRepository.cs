using Lucene.Net.Index;
using Lucene.Net.Search;
using Search.Entities;
using Search.Reader.Application.Interfaces;
using Search.Reader.Persistence.Indexing;

namespace Search.Reader.Persistence.Repositories;

internal sealed class CharacteristicNameRepository(ReplicaIndex<Characteristic> index) : ICharacteristicNameRepository
{
	private static readonly IReadOnlyDictionary<int, string> Empty = new Dictionary<int, string>();

	private CachedNames? _cached;

	public IReadOnlyDictionary<int, string> GetNames()
	{
		if (!index.IsReady)
			return Empty;

		return index.Search(searcher =>
		{
			var version = searcher.IndexReader is DirectoryReader reader ? reader.Version : -1;
			if (Volatile.Read(ref _cached) is { } cached && cached.Version == version)
				return cached.Names;

			var names = Load(searcher);
			Volatile.Write(ref _cached, new CachedNames(version, names));
			return names;
		});
	}

	private Dictionary<int, string> Load(IndexSearcher searcher)
	{
		var names = new Dictionary<int, string>();
		foreach (var leaf in searcher.IndexReader.Leaves)
		{
			var liveDocs = leaf.AtomicReader.LiveDocs;
			for (var doc = 0; doc < leaf.AtomicReader.MaxDoc; doc++)
			{
				if (liveDocs is not null && !liveDocs.Get(doc)) continue;
				var characteristic = index.Load(searcher, leaf.DocBase + doc);
				names[characteristic.Id] = characteristic.Name;
			}
		}

		return names;
	}

	private sealed record CachedNames(long Version, IReadOnlyDictionary<int, string> Names);
}
