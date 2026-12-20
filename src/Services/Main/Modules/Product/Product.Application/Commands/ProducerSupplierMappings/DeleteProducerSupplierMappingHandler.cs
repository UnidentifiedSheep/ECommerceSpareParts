using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Producer;
using MediatR;

namespace Main.Modules.Product.Application.Commands.ProducerSupplierMappings;

[Transactional]
[AutoSave]
public record DeleteProducerSupplierMappingCommand(int Id) : ICommand;

public class DeleteProducerSupplierMappingHandler(
	IRepository<ProducerSupplierMapping, int> repository,
	IUnitOfWork unitOfWork) : ICommandHandler<DeleteProducerSupplierMappingCommand>
{
	public async Task<Unit> Handle(
		DeleteProducerSupplierMappingCommand request,
		CancellationToken cancellationToken)
	{
		var mapping = await repository.GetById(request.Id, cancellationToken) ??
			throw new ProducersSupplierMappingNotFoundException(request.Id);
		unitOfWork.Remove(mapping);
		return Unit.Value;
	}
}
