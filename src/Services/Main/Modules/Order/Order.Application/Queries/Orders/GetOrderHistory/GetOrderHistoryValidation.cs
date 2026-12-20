using Application.Common.Validators;
using FluentValidation;

namespace Main.Modules.Order.Application.Queries.Orders.GetOrderHistory;

public sealed class GetOrderHistoryValidation : AbstractValidator<GetOrderHistoryQuery>
{
	public GetOrderHistoryValidation()
		=> RuleFor(query => query.Pagination).SetValidator(new PaginationValidator());
}
