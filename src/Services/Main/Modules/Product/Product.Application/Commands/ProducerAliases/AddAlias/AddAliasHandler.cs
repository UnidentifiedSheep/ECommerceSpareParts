using Application.Common.Attributes;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Product.Producer;
using MediatR;

namespace Main.Modules.Product.Application.Commands.ProducerAliases.AddAlias;

[AutoSave]
[Transactional]
public record AddAliasCommand(int ProducerId, string Alias) : ICommand<Unit>;

public class AddAliasHandler(IUnitOfWork unitOfWork) : ICommandHandler<AddAliasCommand>
{
	public async Task<Unit> Handle(AddAliasCommand request, CancellationToken cancellationToken)
	{
		var model = ProducerAlias.Create(request.ProducerId, request.Alias);
		await unitOfWork.AddAsync(model, cancellationToken);
		return Unit.Value;
	}
}
