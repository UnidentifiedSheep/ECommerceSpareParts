using Application.Common;
using Application.Common.Extensions;
using Application.Common.Validators;
using FluentValidation;
using Search.Abstractions;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Application.Validators.CatalogueSearch;
using Search.Enums;

namespace Search.Reader.Application.Queries.Search.Catalogue;

public sealed class SearchInCatalogueValidation : AbstractValidator<SearchInCatalogueQuery>
{
	public SearchInCatalogueValidation()
	{
		RuleFor(x => x.Query)
			.MaximumLength(200)
			.WithLocalizableError(SearchStringMaxLengthMessage.Create(200));

		RuleFor(x => x.Targets)
			.NotEmpty()
			.WithLocalizableError(CatalogueSearchTargetsRequiredMessage.Instance);
		RuleForEach(x => x.Targets)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchTargetInvalidMessage.Instance);

		RuleForEach(x => x.SkuModes)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchMatchModeInvalidMessage.Instance);
		RuleForEach(x => x.NameModes)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchMatchModeInvalidMessage.Instance);
		RuleFor(x => x.CandidateMappingStatus)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchCandidateMappingStatusInvalidMessage.Instance);

		RuleFor(x => x)
			.Must(x => string.IsNullOrWhiteSpace(x.Query) || x.SkuModes.Count > 0 || x.NameModes.Count > 0)
			.WithLocalizableError(CatalogueSearchTextModeRequiredMessage.Instance);

		RuleFor(x => x)
			.Must(HasApplicableMode)
			.WithLocalizableError(new CatalogueSearchFuzzyQueryMinLengthMessage().WithCount(SearchMatchRules.MinLength(SearchMatchType.Fuzzy)));

		RuleFor(x => x.ProducerIds)
			.Must(ids => ids.Count <= 100)
			.WithLocalizableError(new CatalogueSearchProducerCountMaxMessage().WithCount(100));
		RuleFor(x => x.ProductGroupIds)
			.Must(ids => ids is null || ids.Count <= 100)
			.WithLocalizableError(new CatalogueSearchProductGroupCountMaxMessage().WithCount(100));

		RuleFor(x => x.ProductCriteria!)
			.SetValidator(new ProductAttributeCriteriaValidator())
			.When(x => x.ProductCriteria is not null);

		RuleFor(x => x)
			.Must(x => x.ProductCriteria is null || x.Targets.Contains(SearchTarget.Products))
			.WithLocalizableError(CatalogueSearchCriteriaProductTargetRequiredMessage.Instance);

		RuleFor(x => x.Pagination).SetValidator(new PaginationValidator());
	}

	private static bool HasApplicableMode(SearchInCatalogueQuery query)
	{
		var length = query.Query?.Trim().Length ?? 0;
		if (length == 0 || length >= SearchMatchRules.MinLength(SearchMatchType.Fuzzy))
			return true;

		return query.SkuModes.Any(mode => mode != SearchMatchType.Fuzzy) ||
			query.NameModes.Any(mode => mode != SearchMatchType.Fuzzy);
	}
}
