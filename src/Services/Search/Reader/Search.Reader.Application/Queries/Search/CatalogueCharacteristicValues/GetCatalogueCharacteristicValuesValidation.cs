using Application.Common.Extensions;
using FluentValidation;
using Search.Abstractions;
using Search.Reader.Application.Validators.CatalogueSearch;

namespace Search.Reader.Application.Queries.Search.CatalogueCharacteristicValues;

public sealed class GetCatalogueCharacteristicValuesValidation : AbstractValidator<GetCatalogueCharacteristicValuesQuery>
{
	public GetCatalogueCharacteristicValuesValidation()
	{
		Include(new CatalogueProductFilterValidator<GetCatalogueCharacteristicValuesQuery>());

		RuleFor(x => x.CharacteristicId)
			.GreaterThan(0)
			.WithLocalizableError(CatalogueSearchCriteriaCharacteristicIdInvalidMessage.Instance);
	}
}
