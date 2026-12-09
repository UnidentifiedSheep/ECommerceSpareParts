using FluentAssertions;
using Main.Entities.Product.Product.Enrichment;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class CatalogueCandidateMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<CatalogueCandidateMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesCandidate_WhenTargetHasNone()
	{
		var candidate = await CandidateAsync(Source.Id);

		(await CountAsync()).Should().Be(1);
		await MergeAsync();

		(await LoadAsync<CatalogueCandidate>()).Single(x => x.Id == candidate.Id).ProductId.Should().Be(Target.Id);
	}

	[Fact]
	public async Task DetachesCandidate_WhenTargetAlreadyHasOne()
	{
		var sourceCandidate = await CandidateAsync(Source.Id);
		var targetCandidate = await CandidateAsync(Target.Id);

		await MergeAsync();

		var candidates = await LoadAsync<CatalogueCandidate>();
		candidates.Single(x => x.Id == sourceCandidate.Id).ProductId.Should().BeNull();
		candidates.Single(x => x.Id == targetCandidate.Id).ProductId.Should().Be(Target.Id);
	}

	private Task<CatalogueCandidate> CandidateAsync(int productId)
		=> new CatalogueCandidateBuilder(Faker)
			.WithProductId(productId)
			.WithProducerId(Source.ProducerId)
			.BuildAndAddToDb(Context, CancellationToken);
}
