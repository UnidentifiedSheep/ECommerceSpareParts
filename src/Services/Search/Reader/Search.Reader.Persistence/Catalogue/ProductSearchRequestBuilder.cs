using Extensions;
using Lucene.Net.Search;
using Search.Index.Schemas;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Models.Searching;
using Search.Reader.Persistence.Querying;

namespace Search.Reader.Persistence.Catalogue;

internal sealed class ProductSearchRequestBuilder(ProductIndexSchema schema)
{
	public SearchRequest Build(ProductSearchCriteria criteria)
	{
		var query = BuildQuery(criteria);
		var sort = string.IsNullOrWhiteSpace(criteria.Text.Query) && criteria.SortBy.Count == 0
			? Sort.INDEXORDER
			: schema.ToSort(criteria.SortBy);
		return new SearchRequest(query, sort, criteria.Pagination, CatalogueHighlightQuery.From(criteria.Text));
	}

	public Query BuildQuery(ProductSearchCriteria criteria)
		=> QueryParts.ApplyFilter(
			CatalogueTextQuery.Build(criteria.Text, schema.NormalizedSku, schema.Name),
			Filter(criteria));

	private BooleanQuery? Filter(ProductSearchCriteria criteria)
	{
		var filter = QueryParts.NewFilter();
		if (criteria.ProducerIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProducerIds.Select(schema.ProducerId.Equal)), Occur.MUST);
		if (criteria.ProductGroupIds.Count > 0)
			filter.Add(QueryParts.Any(criteria.ProductGroupIds.Select(schema.ProductGroupId.Equal)), Occur.MUST);
		if (criteria.Attributes is { } attributes)
			AddAttributes(filter, attributes);
		return QueryParts.NonEmpty(filter);
	}

	private void AddAttributes(BooleanQuery filter, ProductAttributeCriteria criteria)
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
				condition.Add(
					QueryParts.Any(values.Select(value => new TermQuery(entry.Term(value.ToNormalized())))),
					Occur.MUST);
			if (characteristic.NumericRange is { } range)
				RangeQuery.AddTo(condition, entry.Range, range);
			filter.Add(condition, characteristic.Exists == false ? Occur.MUST_NOT : Occur.MUST);
		}
	}
}
