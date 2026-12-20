using System.Data;
using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Domain.Extensions;
using Exceptions;
using Main.Entities;
using Main.Entities.Order.Exceptions;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Interfaces.Persistence;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Sale.Abstractions.Interfaces;
using Main.Modules.Sale.Abstractions.Models;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Main.Modules.Order.Application.Commands.Orders.IssueOrders;

[Transactional(
	IsolationLevel.ReadCommitted,
	30,
	2)]
[AutoSave]
public sealed record IssueOrdersCommand(
	Guid OrganizationId,
	Guid BuyerUserId,
	string StorageCode,
	DateTime SaleDateTime,
	IReadOnlyCollection<IssueOrderDto> Orders,
	IReadOnlyCollection<NewSaleContentDto> ExtraLines,
	string? Comment = null,
	decimal? PayedSum = null,
	bool ForcePayment = false) : ICommand<IssueOrdersResult>;

public sealed record IssueOrdersResult(Guid SaleId);

public sealed class IssueOrdersHandler(
	IOrderRepository repository,
	ISaleIssuer saleIssuer) : ICommandHandler<IssueOrdersCommand, IssueOrdersResult>
{
	public async Task<IssueOrdersResult> Handle(IssueOrdersCommand request, CancellationToken cancellationToken)
	{
		var orders = (await repository.ListForUpdateAsync(
				request.Orders.Select(dto => dto.OrderId).ToArray(),
				cancellationToken))
			.ToDictionary(order => order.Id);

		var lines = new List<(DomainOrder Order, OrderItem Item, int Quantity, string? Comment)>();
		foreach (var dto in request.Orders)
		{
			var order = orders.GetValueOrDefault(dto.OrderId) ?? throw new OrderNotFoundException(dto.OrderId);
			order.ValidateVersion(dto.RowVersion);
			if (order.OrganizationId != request.OrganizationId)
				throw new InvalidInputException(OrderIssueOrganizationMismatchMessage.Instance);

			foreach (var itemDto in dto.Items)
			{
				var item = FindItem(order, itemDto.OrderItemId);
				order.EnsureCanIssue(item, itemDto.Quantity);
				lines.Add((order, item, itemDto.Quantity, itemDto.Comment));
			}
		}

		var currencies = orders.Values.Select(order => order.CurrencyId).Distinct().ToArray();
		if (currencies.Length != 1)
			throw new InvalidInputException(OrderIssueCurrencyMismatchMessage.Instance);

		var issued = await saleIssuer.IssueAsync(
			new IssueSaleRequest(
				request.BuyerUserId,
				request.OrganizationId,
				currencies[0],
				request.StorageCode,
				request.SaleDateTime,
				lines.Select(line => new NewSaleContentDto
					{
						ProductId = line.Item.ProductId,
						Count = line.Quantity,
						OriginalPrice = line.Item.UnitPrice!.Value,
						DiscountedPrice = line.Item.EffectivePrice!.Value,
						Comment = line.Comment
					})
					.Concat(request.ExtraLines)
					.ToArray(),
				request.Comment,
				request.PayedSum,
				request.ForcePayment),
			cancellationToken);

		for (var i = 0; i < lines.Count; i++)
			lines[i].Order.Issue(lines[i].Item, issued.SaleContentIds[i], lines[i].Quantity);

		return new IssueOrdersResult(issued.SaleId);
	}

	private static OrderItem FindItem(DomainOrder order, int orderItemId)
		=> order.Items.FirstOrDefault(item => item.Id == orderItemId)
			?? throw new InvalidInputException(OrderItemNotFoundMessage.Instance);
}
