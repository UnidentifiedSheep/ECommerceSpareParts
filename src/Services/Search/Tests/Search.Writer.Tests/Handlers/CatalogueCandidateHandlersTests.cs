using Contracts.Models.CatalogueCandidate;
using Contracts.ProductEnrichment;
using FluentAssertions;
using Moq;
using Search.Entities;
using Search.Writer.Application.Commands.CatalogueCandidates.DeleteCatalogueCandidates;
using Search.Writer.Application.Commands.CatalogueCandidates.UpsertCatalogueCandidates;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Tests.Handlers;

public class CatalogueCandidateHandlersTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Upsert_NormalizesCandidateAndKeepsNewestEventPerCandidate()
	{
		var id = Guid.NewGuid();
		IReadOnlyCollection<CatalogueCandidate>? written = null;
		var writer = new Mock<ICatalogueCandidateIndexWriter>();
		writer.Setup(value => value.Upsert(It.IsAny<IReadOnlyCollection<CatalogueCandidate>>(), Token))
			.Callback<IReadOnlyCollection<CatalogueCandidate>, CancellationToken>((candidates, _) => written = candidates)
			.Returns(Task.CompletedTask);

		await new UpsertCatalogueCandidatesHandler(writer.Object).Handle(
			new UpsertCatalogueCandidatesCommand(
			[
				Event(id, DateTime.UtcNow.AddMinutes(-1), "OLD-1", null, "Old"),
				Event(id, DateTime.UtcNow, " MANN W-712 ", 42, " Фильтр ", "фильтр", " ", "Filter")
			]),
			Token);

		written.Should()
			.ContainSingle()
			.Which.Should()
			.BeEquivalentTo(new CatalogueCandidate
			{
				Id = id,
				Sku = "MANN W-712",
				NormalizedSku = "mannw712",
				ProducerId = 3,
				MappedProductId = 42,
				Names = ["Фильтр", "Filter"]
			});
	}

	[Fact]
	public async Task Delete_PassesDistinctIds()
	{
		var id = Guid.NewGuid();
		var writer = new Mock<ICatalogueCandidateIndexWriter>();

		await new DeleteCatalogueCandidatesHandler(writer.Object).Handle(
			new DeleteCatalogueCandidatesCommand([id, id]),
			Token);

		writer.Verify(value => value.Delete(
			It.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { id })),
			Token));
	}

	private static CatalogueCandidateUpdatedEvent Event(
		Guid id,
		DateTime occurredAt,
		string sku,
		int? mappedProductId,
		params string[] names)
		=> new()
		{
			OccuredAt = occurredAt,
			Candidate = new CatalogueCandidateContractDto
			{
				Id = id,
				Sku = sku,
				ProducerId = 3,
				MappedProductId = mappedProductId,
				Names = names
			}
		};
}
