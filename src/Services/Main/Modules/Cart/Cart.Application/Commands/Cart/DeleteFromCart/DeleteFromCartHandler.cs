using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Cart.Exceptions;
using MediatR;

namespace Main.Modules.Cart.Application.Commands.Cart.DeleteFromCart;

[AutoSave]
[Transactional]
public record DeleteFromCartCommand(Guid UserId, int ProductId) : ICommand;

public class DeleteFromCartHandler(
	IRepository<Entities.Cart.Cart.Cart, (Guid, int)> repository,
	IUnitOfWork unitOfWork) : ICommandHandler<DeleteFromCartCommand>
{
	public async Task<Unit> Handle(DeleteFromCartCommand request, CancellationToken cancellationToken)
	{
		var cartItem = await repository.GetById((request.UserId, request.ProductId), cancellationToken) ??
			throw new CartItemNotFoundException(request.ProductId);

		unitOfWork.Remove(cartItem);
		return Unit.Value;
	}
}
