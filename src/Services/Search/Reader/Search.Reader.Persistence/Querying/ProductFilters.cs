using Extensions;
using Lucene.Net.Search;
using Search.Enums;
using Search.Index.Schemas;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Persistence.Querying;

internal static class ProductFilters
{
	public static BooleanQuery Build(ProductIndexSchema schema, CatalogueSearchCriteria criteria)
	{
		var filter = QueryParts.NewFilter();
		filter.Add(NotReady(schema), Occur.MUST_NOT);
		if (criteria.ProducerIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProducerIds.Select(schema.ProducerId.Equal)), Occur.MUST);
		if (criteria.ProductGroupIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProductGroupIds.Select(schema.ProductGroupId.Equal)), Occur.MUST);
		if (criteria.ProductCriteria is { } product)
			AddProductCriteria(filter, schema, product);
		return filter;
	}

	public static Query NotReady(ProductIndexSchema schema)
		=> schema.ReadinessStatus.Range((int)ProductReadinessStatus.Partial, (int)ProductReadinessStatus.Deleted);

	public static bool HasCriteria(CatalogueSearchCriteria criteria)
		=> criteria.ProducerIds.Count > 0 ||
			criteria.ProductGroupIds.Count > 0 ||
			criteria.ProductCriteria is not null;

	private static void AddProductCriteria(BooleanQuery filter, ProductIndexSchema schema, ProductSearchCriteria criteria)
	{
		if (criteria.Weight is { } weight)
			RangeQuery.AddTo(filter, schema.Weight.Range, weight.Range, 1m.ToKg(weight.Unit));

		if (criteria.Dimensions is { } dimensions)
		{
			var scale = dimensions.Unit.GetMetersScale();
			if (dimensions.Length is { } length) RangeQuery.AddTo(filter, schema.Length.Range, length, scale);
			if (dimensions.Width is { } width) RangeQuery.AddTo(filter, schema.Width.Range, width, scale);
			if (dimensions.Height is { } height) RangeQuery.AddTo(filter, schema.Height.Range, height, scale);
			if (dimensions.Volume is { } volume)
				RangeQuery.AddTo(filter, schema.Volume.Range, volume, scale * scale * scale);
		}

		foreach (var characteristic in criteria.Characteristics)
		{
			var entry = schema.Characteristics[characteristic.CharacteristicId];
			var condition = new BooleanQuery { { entry.Exists(), Occur.MUST } };
			if (characteristic.Values is { } values)
				condition.Add(QueryParts.Any(values.Select(value => new TermQuery(entry.Term(value)))), Occur.MUST);
			if (characteristic.NumericRange is { } range)
				RangeQuery.AddTo(condition, entry.Range, range);
			filter.Add(condition, characteristic.Exists == false ? Occur.MUST_NOT : Occur.MUST);
		}
	}
}
