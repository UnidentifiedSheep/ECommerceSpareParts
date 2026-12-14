using Lucene.Net.Search;
using Search.Entities;
using Search.Index.Schemas;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Execution;

internal static class CharacteristicValueFacets
{
	public static IReadOnlyList<CharacteristicValueFacet> Execute(
		ReplicaIndex<Product> index,
		ProductIndexSchema schema,
		Query query,
		int characteristicId)
	{
		using var activity = index.Telemetry.ActivitySource.StartActivity("search.characteristic_values");
		activity?.SetTag("search.index", index.Schema.IndexName);
		activity?.SetTag("search.characteristic_id", characteristicId);
		var characteristics = schema.Characteristics;
		var withCharacteristic = new BooleanQuery
		{
			{ query, Occur.MUST },
			{ characteristics[characteristicId].Exists(), Occur.MUST }
		};
		var visible = QueryParts.ExcludeHidden(withCharacteristic, index.Schema.Hidden);
		var collector = new CharacteristicValueCollector(
			characteristics.ValuesName,
			characteristics.ValuesFrom(characteristicId),
			characteristics.ValuesTo(characteristicId),
			characteristics.ValueOf);
		var result = index.Search(searcher =>
		{
			searcher.Search(visible, collector);
			return collector.ToFacets();
		});
		activity?.SetTag("search.total_hits", collector.Hits);
		return result;
	}
}
