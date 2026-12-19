using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using MediatR;

namespace Main.Modules.Cart.Application.Commands.Cart.AddToCart;

[AutoSave]
[Transactional]
public record AddToCartCommand(Guid UserId, int ProductId, int Count) : ICommand;

public class AddToCartHandler(IUnitOfWork unitOfWork) : ICommandHandler<AddToCartCommand>
{
	public async Task<Unit> Handle(AddToCartCommand request, CancellationToken cancellationToken)
	{
		var cart = Entities.Cart.Cart.Cart.Create(
			request.UserId,
			request.ProductId,
			request.Count);
		await unitOfWork.AddAsync(cart, cancellationToken);
		return Unit.Value;
	}
}
