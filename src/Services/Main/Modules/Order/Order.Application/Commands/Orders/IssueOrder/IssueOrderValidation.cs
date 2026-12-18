using Application.Common.Extensions;
using FluentValidation;
using Main.Entities;

namespace Main.Modules.Order.Application.Commands.Orders.IssueOrder;

public sealed class IssueOrderValidation : AbstractValidator<IssueOrderCommand>
{
	public IssueOrderValidation()
	{
		RuleFor(x => x.OrderId).NotEmpty().WithLocalizableError(OrderInputInvalidMessage.Instance);
		RuleFor(x => x.BuyerUserId).NotEmpty().WithLocalizableError(OrderIssueBuyerRequiredMessage.Instance);
		RuleFor(x => x.StorageCode).MaximumLength(128).WithLocalizableError(OrderInputInvalidMessage.Instance);
		RuleFor(x => x.Items).NotEmpty().WithLocalizableError(OrderItemsInvalidMessage.Instance);
		RuleFor(x => x.Items)
			.Must(items => items.Select(item => item.OrderItemId).Distinct().Count() == items.Count)
			.WithLocalizableError(OrderItemsInvalidMessage.Instance)
			.When(x => x.Items != null);
		RuleForEach(x => x.Items)
			.ChildRules(item =>
			{
				item.RuleFor(x => x.OrderItemId).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
				item.RuleFor(x => x.Quantity).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
			});
	}
}
