using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductContentMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductContentMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesContentsOnBothSides_TargetWinsAndSelfReferencesAreDropped()
	{
		var (child, sharedChild, parent, sharedParent) =
			(Products[2].Id, Products[3].Id, Products[4].Id, Products[5].Id);

		await AddAsync(
			ProductContent.Create(Source.Id, child, 2),
			ProductContent.Create(Source.Id, sharedChild, 5),
			ProductContent.Create(Target.Id, sharedChild, 1),
			ProductContent.Create(Source.Id, Target.Id, 3),
			ProductContent.Create(parent, Source.Id, 4),
			ProductContent.Create(sharedParent, Source.Id, 6),
			ProductContent.Create(sharedParent, Target.Id, 7));

		(await CountAsync()).Should().Be(5);
		await MergeAsync();

		(await LoadAsync<ProductContent>())
			.Select(x => (x.ParentProductId, x.ChildProductId, x.Quantity))
			.Should()
			.BeEquivalentTo(
			[
				(Target.Id, child, 2),
				(Target.Id, sharedChild, 1),
				(parent, Target.Id, 4),
				(sharedParent, Target.Id, 7)
			]);
	}
}
