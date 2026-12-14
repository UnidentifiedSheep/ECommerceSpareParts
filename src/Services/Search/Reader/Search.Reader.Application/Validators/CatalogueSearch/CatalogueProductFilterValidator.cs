using Application.Common;
using Application.Common.Extensions;
using FluentValidation;
using Search.Abstractions;
using Search.Enums;
using Search.Reader.Application.Interfaces;
using Search.Reader.Application.Models.CatalogueSearch;

namespace Search.Reader.Application.Validators.CatalogueSearch;

public sealed class CatalogueProductFilterValidator<T> : AbstractValidator<T> where T : ICatalogueProductFilter
{
	public CatalogueProductFilterValidator()
	{
		RuleFor(x => x.Query)
			.MaximumLength(200)
			.WithLocalizableError(SearchStringMaxLengthMessage.Create(200));

		RuleForEach(x => x.SkuModes)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchMatchModeInvalidMessage.Instance);
		RuleForEach(x => x.NameModes)
			.IsInEnum()
			.WithLocalizableError(CatalogueSearchMatchModeInvalidMessage.Instance);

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
	}

	private static bool HasApplicableMode(T filter)
	{
		var length = filter.Query?.Trim().Length ?? 0;
		if (length == 0 || length >= SearchMatchRules.MinLength(SearchMatchType.Fuzzy))
			return true;

		return filter.SkuModes.Any(mode => mode != SearchMatchType.Fuzzy) ||
			filter.NameModes.Any(mode => mode != SearchMatchType.Fuzzy);
	}
}
