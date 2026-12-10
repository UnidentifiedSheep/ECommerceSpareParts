using Application.Common.Interfaces.Cqrs;
using MediatR;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Commands.CatalogueCandidates.DeleteCatalogueCandidates;

public sealed record DeleteCatalogueCandidatesCommand(IReadOnlyCollection<Guid> Ids) : ICommand;

public sealed class DeleteCatalogueCandidatesHandler(ICatalogueCandidateIndexWriter writer)
	: ICommandHandler<DeleteCatalogueCandidatesCommand>
{
	public async Task<Unit> Handle(DeleteCatalogueCandidatesCommand request, CancellationToken cancellationToken)
	{
		await writer.Delete(request.Ids.Distinct().ToArray(), cancellationToken);
		return Unit.Value;
	}
}
