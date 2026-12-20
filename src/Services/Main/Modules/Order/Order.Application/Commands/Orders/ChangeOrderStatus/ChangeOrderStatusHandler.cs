using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Domain.Extensions;
using Exceptions;
using Main.Entities;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Exceptions;
using Main.Modules.Order.Application.Interfaces.Persistence;
using MediatR;

namespace Main.Modules.Order.Application.Commands.Orders.ChangeOrderStatus;

[Transactional]
[AutoSave]
public record ChangeOrderStatusCommand(
	Guid OrderId,
	Guid ActorId,
	OrderStatus DesiredStatus,
	uint RowVersion) : ICommand;

public class ChangeOrderStatusHandler(
	IOrderRepository repository
) : ICommandHandler<ChangeOrderStatusCommand>
{
	public async Task<Unit> Handle(ChangeOrderStatusCommand request, CancellationToken cancellationToken)
	{
		var order = await repository.GetForUpdateAsync(request.OrderId, cancellationToken)
			?? throw new OrderNotFoundException(request.OrderId);

		order.ValidateVersion(request.RowVersion);

		switch (request.DesiredStatus)
		{
			case OrderStatus.Confirmed:
				order.Confirm(request.ActorId);
				break;
			case OrderStatus.Cancelled:
				order.Cancel();
				break;
			default:
				throw new InvalidInputException(OrderChangeNotAllowedMessage.Instance);
		}

		return Unit.Value;
	}
}
