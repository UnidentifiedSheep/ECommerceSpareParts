using Application.Common.Interfaces.Cqrs;
using Contracts.ProductEnrichment;
using Extensions;
using MediatR;
using Search.Writer.Application.Interfaces;
using CatalogueCandidateDocument = Search.Entities.CatalogueCandidate;

namespace Search.Writer.Application.Commands.CatalogueCandidates.UpsertCatalogueCandidates;

public sealed record UpsertCatalogueCandidatesCommand(IReadOnlyCollection<CatalogueCandidateUpdatedEvent> Events)
	: ICommand;

public sealed class UpsertCatalogueCandidatesHandler(ICatalogueCandidateIndexWriter writer)
	: ICommandHandler<UpsertCatalogueCandidatesCommand>
{
	public async Task<Unit> Handle(UpsertCatalogueCandidatesCommand request, CancellationToken cancellationToken)
	{
		var documents = request.Events
			.GroupBy(x => x.Candidate.Id)
			.Select(group => MapDocument(group.OrderByDescending(x => x.OccuredAt).First()))
			.ToArray();

		await writer.Upsert(documents, cancellationToken);
		return Unit.Value;
	}

	private static CatalogueCandidateDocument MapDocument(CatalogueCandidateUpdatedEvent @event)
	{
		var candidate = @event.Candidate;
		return new CatalogueCandidateDocument
		{
			Id = candidate.Id,
			Sku = candidate.Sku.Trim(),
			NormalizedSku = candidate.Sku.OnlyCharacterToLower(),
			ProducerId = candidate.ProducerId,
			MappedProductId = candidate.MappedProductId,
			Names = candidate.Names
				.Where(x => !string.IsNullOrWhiteSpace(x))
				.Select(x => x.Trim())
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList()
		};
	}
}
