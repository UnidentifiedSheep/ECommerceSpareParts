using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Product;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Products.RemoveProductContent;

[AutoSave]
[Transactional]
public record RemoveProductContentCommand(int ParentProductId, int ChildProductId) : ICommand;

public class RemoveProductContentHandler(
	IRepository<ProductContent, (int, int)> repository,
	IUnitOfWork unitOfWork) : ICommandHandler<RemoveProductContentCommand>
{
	public async Task<Unit> Handle(RemoveProductContentCommand request, CancellationToken cancellationToken)
	{
		var content =
			await repository.GetById((request.ParentProductId, request.ChildProductId), cancellationToken) ??
			throw new ProductContentNotFoundException(request.ParentProductId, request.ChildProductId);
		unitOfWork.Remove(content);
		return Unit.Value;
	}
}
