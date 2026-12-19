using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Domain.Extensions;
using Exceptions;
using Main.Entities;
using Main.Entities.Order.Exceptions;
using Main.Modules.Order.Application.Interfaces.Persistence;
using Main.Modules.Order.Application.Orders.Dtos;

namespace Main.Modules.Order.Application.Commands.Orders.UpsertOrder;

[AutoSave]
[Transactional(retryDelayMs: 10, retryCount: 2)]
public record UpsertOrderCommand(
	UpsertOrderDto Order) : ICommand<UpsertOrderResult>;

public record UpsertOrderResult(Guid OrderId);

public class UpsertOrderHandler(
	IOrderRepository repository,
	IUnitOfWork unitOfWork
) : ICommandHandler<UpsertOrderCommand, UpsertOrderResult>
{
	public async Task<UpsertOrderResult> Handle(
		UpsertOrderCommand request,
		CancellationToken cancellationToken)
	{
		var dto = request.Order;
		var order = await GetOrder(dto, cancellationToken);

		if (order.OrganizationId != dto.OrganizationId)
			throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);

		order.ChangeUser(dto.UserId);
		order.ChangeCurrency(dto.CurrencyId);
		order.ChangeStorage(dto.StorageCode);

		ProcessItems(dto, order);

		return new UpsertOrderResult(order.Id);
	}

	private static void ProcessItems(UpsertOrderDto dto, Entities.Order.Order.Order order)
	{
		var existingItems = order.Items.ToDictionary(x => x.Id);
		var requestedIds =
			dto.Items.Where(item => item.Id.HasValue).Select(item => item.Id!.Value).ToHashSet();
		var toRemove = existingItems.Values.Where(item => !requestedIds.Contains(item.Id)).ToArray();

		foreach (var upDto in dto.Items)
		{
			if (upDto.Id == null)
			{
				order.AddItem(upDto.ProductId, upDto.Count, upDto.UnitPrice, upDto.DiscountedPrice);
				continue;
			}

			if (!existingItems.TryGetValue(upDto.Id.Value, out var existing))
				throw new InvalidInputException(OrderItemNotFoundMessage.Instance);

			order.ChangeItemPrice(existing, upDto.UnitPrice, upDto.DiscountedPrice);

			order.ChangeItemCount(existing, upDto.Count);
			order.ChangeItemProduct(existing, upDto.ProductId);
		}

		foreach (var item in toRemove)
			order.RemoveItem(item);
	}

	private async Task<Entities.Order.Order.Order> GetOrder(UpsertOrderDto dto, CancellationToken ct)
	{
		var order = dto.Id.HasValue
			? await repository.GetForUpdateAsync(dto.Id.Value, ct) ?? throw new OrderNotFoundException(dto.Id.Value)
			: Entities.Order.Order.Order.CreateManual(
				dto.OrganizationId,
				dto.UserId,
				dto.CurrencyId);

		if (dto.Id.HasValue)
			order.ValidateVersion(
				dto.RowVersion ??
				throw new InvalidInputException(OrderRowVersionRequiredMessage.Instance));
		else
			await unitOfWork.AddAsync(order, ct);

		return order;
	}
}
