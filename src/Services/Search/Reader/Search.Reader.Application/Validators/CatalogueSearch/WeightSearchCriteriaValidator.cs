using Application.Common.Extensions;
using FluentValidation;
using Search.Abstractions;
using Search.Reader.Application.Models.CatalogueSearch.Criteria;

namespace Search.Reader.Application.Validators.CatalogueSearch;

public sealed class WeightSearchCriteriaValidator : AbstractValidator<WeightSearchCriteria>
{
	public WeightSearchCriteriaValidator()
	{
		RuleFor(criteria => criteria.Unit)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchCriteriaUnitInvalidMessage.Instance);

		RuleFor(criteria => criteria.Range)
			.NotNull()
			.WithLocalizableError(CatalogueSearchCriteriaRangeInvalidMessage.Instance)
			.SetValidator(new SearchRangeCriteriaValidator<decimal>());
	}
}
