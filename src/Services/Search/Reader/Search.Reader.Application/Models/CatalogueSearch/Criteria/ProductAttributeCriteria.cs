namespace Search.Reader.Application.Models.CatalogueSearch.Criteria;

public sealed record ProductAttributeCriteria
{
	public WeightSearchCriteria? Weight { get; init; }
	public DimensionsSearchCriteria? Dimensions { get; init; }
	public IReadOnlyList<CharacteristicSearchCriteria> Characteristics { get; init; } = [];

	public bool IsEmpty => Weight is null && Dimensions is null && Characteristics.Count == 0;
}
