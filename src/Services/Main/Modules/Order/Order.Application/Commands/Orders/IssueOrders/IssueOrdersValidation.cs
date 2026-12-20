using Application.Common.Extensions;
using FluentValidation;
using Main.Entities;

namespace Main.Modules.Order.Application.Commands.Orders.IssueOrders;

public sealed class IssueOrdersValidation : AbstractValidator<IssueOrdersCommand>
{
	public IssueOrdersValidation()
	{
		RuleFor(x => x.OrganizationId).NotEmpty().WithLocalizableError(OrderInputInvalidMessage.Instance);
		RuleFor(x => x.BuyerUserId).NotEmpty().WithLocalizableError(OrderIssueBuyerRequiredMessage.Instance);
		RuleFor(x => x.StorageCode)
			.NotEmpty()
			.WithLocalizableError(OrderStorageRequiredMessage.Instance)
			.MaximumLength(128)
			.WithLocalizableError(OrderInputInvalidMessage.Instance);
		RuleFor(x => x.Orders).NotEmpty().WithLocalizableError(OrderItemsInvalidMessage.Instance);
		RuleFor(x => x.Orders)
			.Must(orders => orders.Select(order => order.OrderId).Distinct().Count() == orders.Count)
			.WithLocalizableError(OrderItemsInvalidMessage.Instance);
		RuleFor(x => x.Orders)
			.Must(orders =>
			{
				var items = orders.SelectMany(order => order.Items).ToArray();
				return items.Select(item => item.OrderItemId).Distinct().Count() == items.Length;
			})
			.WithLocalizableError(OrderItemsInvalidMessage.Instance);
		RuleForEach(x => x.Orders)
			.ChildRules(order =>
			{
				order.RuleFor(x => x.OrderId).NotEmpty().WithLocalizableError(OrderInputInvalidMessage.Instance);
				order.RuleFor(x => x.Items).NotEmpty().WithLocalizableError(OrderItemsInvalidMessage.Instance);
				order.RuleForEach(x => x.Items)
					.ChildRules(item =>
					{
						item.RuleFor(x => x.OrderItemId).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
						item.RuleFor(x => x.Quantity).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
						item.RuleFor(x => x.Comment)
							.MaximumLength(256)
							.WithLocalizableError(OrderIssueCommentMaxMessage.Instance);
					});
			});
		RuleForEach(x => x.ExtraLines)
			.ChildRules(line =>
			{
				line.RuleFor(x => x.ProductId).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
				line.RuleFor(x => x.Count).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
				line.RuleFor(x => x.OriginalPrice).GreaterThan(0).WithLocalizableError(OrderItemInvalidMessage.Instance);
				line.RuleFor(x => x.DiscountedPrice)
					.GreaterThan(0)
					.LessThanOrEqualTo(x => x.OriginalPrice)
					.WithLocalizableError(OrderItemInvalidMessage.Instance);
				line.RuleFor(x => x.Comment)
					.MaximumLength(256)
					.WithLocalizableError(OrderIssueCommentMaxMessage.Instance);
			});
	}
}
