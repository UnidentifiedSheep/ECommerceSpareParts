using Application.Common.Extensions;
using FluentValidation;
using Main.Entities;

namespace Main.Modules.Order.Application.Queries.Orders.GetOpenOrderItems;

public sealed class GetOpenOrderItemsValidation : AbstractValidator<GetOpenOrderItemsQuery>
{
	public GetOpenOrderItemsValidation()
	{
		RuleFor(query => query.OrganizationId)
			.NotEmpty()
			.WithLocalizableError(OrderFilterInvalidMessage.Instance);

		RuleFor(query => query.ProductIds)
			.NotEmpty()
			.WithLocalizableError(OrderFilterInvalidMessage.Instance);

		RuleFor(query => query.ProductIds.Count)
			.LessThanOrEqualTo(100)
			.WithLocalizableError(OrderFilterInvalidMessage.Instance);
	}
}
