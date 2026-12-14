using FluentValidation;
using Search.Reader.Application.Validators.CatalogueSearch;

namespace Search.Reader.Application.Queries.Search.CatalogueCharacteristics;

public sealed class GetCatalogueCharacteristicsValidation : AbstractValidator<GetCatalogueCharacteristicsQuery>
{
	public GetCatalogueCharacteristicsValidation()
		=> Include(new CatalogueProductFilterValidator<GetCatalogueCharacteristicsQuery>());
}
