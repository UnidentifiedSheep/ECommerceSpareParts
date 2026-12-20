using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Product;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Products.SetProductContentQuantity;

[AutoSave]
[Transactional]
public record SetProductsContentCountCommand(int ParentProductId, int ChildProductId, int Quantity)
	: ICommand;

public class SetProductContentQuantityHandler(
	IRepository<ProductContent, (int, int)> contentRepository)
	: ICommandHandler<SetProductsContentCountCommand>
{
	public async Task<Unit> Handle(
		SetProductsContentCountCommand request,
		CancellationToken cancellationToken)
	{
		var content =
			await contentRepository.GetById(
				(request.ParentProductId, request.ChildProductId),
				cancellationToken) ?? throw new ProductContentNotFoundException(
				request.ParentProductId,
				request.ChildProductId);
		content.SetQuantity(request.Quantity);

		return Unit.Value;
	}
}
