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

namespace Main.Modules.Order.Application.Commands.Orders.IssueOrder;

[Transactional(
	IsolationLevel.ReadCommitted,
	30,
	2)]
[AutoSave]
public record IssueOrderCommand(
	Guid OrderId,
	uint RowVersion,
	Guid BuyerUserId,
	string? StorageCode,
	DateTime SaleDateTime,
	IReadOnlyCollection<IssueOrderItemDto> Items,
	string? Comment = null,
	decimal? PayedSum = null,
	bool ForcePayment = false) : ICommand<IssueOrderResult>;

public record IssueOrderResult(Guid SaleId);

public class IssueOrderHandler(
	IOrderRepository repository,
	ISaleIssuer saleIssuer) : ICommandHandler<IssueOrderCommand, IssueOrderResult>
{
	public async Task<IssueOrderResult> Handle(IssueOrderCommand request, CancellationToken cancellationToken)
	{
		var order = await repository.GetForUpdateAsync(request.OrderId, cancellationToken)
			?? throw new OrderNotFoundException(request.OrderId);

		order.ValidateVersion(request.RowVersion);

		var storageCode = request.StorageCode.TrimSafe() is { Length: > 0 } requested
			? requested
			: order.StorageCode ?? throw new InvalidInputException(OrderStorageRequiredMessage.Instance);

		var lines = request.Items
			.Select(dto => (Item: FindItem(order, dto.OrderItemId), dto.Quantity))
			.ToArray();
		foreach (var (item, quantity) in lines)
			order.EnsureCanIssue(item, quantity);

		var issued = await saleIssuer.IssueAsync(
			new IssueSaleRequest(
				request.BuyerUserId,
				order.OrganizationId,
				order.CurrencyId,
				storageCode,
				request.SaleDateTime,
				lines.Select(line => new NewSaleContentDto
					{
						ProductId = line.Item.ProductId,
						Count = line.Quantity,
						OriginalPrice = line.Item.UnitPrice!.Value,
						DiscountedPrice = line.Item.EffectivePrice!.Value
					})
					.ToArray(),
				request.Comment,
				request.PayedSum,
				request.ForcePayment),
			cancellationToken);

		for (var i = 0; i < lines.Length; i++)
			order.Issue(lines[i].Item, issued.SaleContentIds[i], lines[i].Quantity);

		return new IssueOrderResult(issued.SaleId);
	}

	private static OrderItem FindItem(Entities.Order.Order.Order order, int orderItemId)
		=> order.Items.FirstOrDefault(item => item.Id == orderItemId)
			?? throw new InvalidInputException(OrderItemNotFoundMessage.Instance);
}
