using Application.Common.Validators;
using FluentValidation;

namespace Main.Modules.Order.Application.Queries.Orders;

public sealed class GetOrderActivityValidation : AbstractValidator<GetOrderActivityQuery>
{
	public GetOrderActivityValidation() => RuleFor(x => x.Pagination)
		.SetValidator(new PaginationValidator());
}
