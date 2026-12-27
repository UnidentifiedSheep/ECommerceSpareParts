using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Producer;
using MediatR;

namespace Main.Modules.Product.Application.Commands.ProducerSourceMappings;

[Transactional]
[AutoSave]
public record DeleteProducerSourceMappingCommand(int Id) : ICommand;

public class DeleteProducerSourceMappingHandler(
	IRepository<ProducerSourceMapping, int> repository,
	IUnitOfWork unitOfWork) : ICommandHandler<DeleteProducerSourceMappingCommand>
{
	public async Task<Unit> Handle(
		DeleteProducerSourceMappingCommand request,
		CancellationToken cancellationToken)
	{
		var mapping = await repository.GetById(request.Id, cancellationToken) ??
			throw new ProducersSourceMappingNotFoundException(request.Id);
		unitOfWork.Remove(mapping);
		return Unit.Value;
	}
}
