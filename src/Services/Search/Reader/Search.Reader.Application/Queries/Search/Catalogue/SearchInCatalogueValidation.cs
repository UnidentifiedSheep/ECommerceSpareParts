using Application.Common.Extensions;
using Application.Common.Validators;
using FluentValidation;
using Search.Abstractions;
using Search.Reader.Application.Validators.CatalogueSearch;
using Search.Enums;

namespace Search.Reader.Application.Queries.Search.Catalogue;

public sealed class SearchInCatalogueValidation : AbstractValidator<SearchInCatalogueQuery>
{
	public SearchInCatalogueValidation()
	{
		Include(new CatalogueProductFilterValidator<SearchInCatalogueQuery>());

		RuleFor(x => x.Targets)
			.NotEmpty()
			.WithLocalizableError(CatalogueSearchTargetsRequiredMessage.Instance);
		RuleForEach(x => x.Targets)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchTargetInvalidMessage.Instance);

		RuleFor(x => x.CandidateMappingStatus)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchCandidateMappingStatusInvalidMessage.Instance);

		RuleFor(x => x)
			.Must(x => x.ProductCriteria is null || x.Targets.Contains(SearchTarget.Products))
			.WithLocalizableError(CatalogueSearchCriteriaProductTargetRequiredMessage.Instance);

		RuleFor(x => x.Pagination).SetValidator(new PaginationValidator());
	}
}
