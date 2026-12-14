namespace Search.Reader.Application.Models.CatalogueSearch;

public sealed record CharacteristicFacet(int CharacteristicId, long ProductCount, CharacteristicNumericRange? Numeric);
