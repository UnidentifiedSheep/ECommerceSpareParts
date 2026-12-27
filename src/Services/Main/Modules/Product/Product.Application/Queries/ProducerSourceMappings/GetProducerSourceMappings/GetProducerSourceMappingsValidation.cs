using Application.Common.Validators;
using FluentValidation;

namespace Main.Modules.Product.Application.Queries.ProducerSourceMappings.GetProducerSourceMappings;

public class GetProducerSourceMappingsValidation : AbstractValidator<GetProducerSourceMappingsQuery>
{
	public GetProducerSourceMappingsValidation()
		=> RuleFor(x => x.Pagination).SetValidator(new PaginationValidator());
}
