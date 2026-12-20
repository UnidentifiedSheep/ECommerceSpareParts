using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Product.Exceptions;
using Main.Modules.Product.Application.Interfaces.Persistence;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Producers;

[AutoSave]
[Transactional]
public record DeleteProducerCommand(int Id) : ICommand;

public class DeleteProducerHandler(IProducerRepository repository, IUnitOfWork unitOfWork)
	: ICommandHandler<DeleteProducerCommand>
{
	public async Task<Unit> Handle(DeleteProducerCommand request, CancellationToken cancellationToken)
	{
		var producerId = request.Id;
		var producer = await repository.GetById(producerId, cancellationToken) ??
			throw new ProducerNotFoundException(producerId);

		await ValidateData(producerId, cancellationToken);

		unitOfWork.Remove(producer);
		return Unit.Value;
	}

	private async Task ValidateData(int id, CancellationToken cancellationToken = default)
	{
		if (await repository.ProducerHasAnyArticle(id, cancellationToken))
			throw new CannotDeleteProducerWithArticlesException();
	}
}
