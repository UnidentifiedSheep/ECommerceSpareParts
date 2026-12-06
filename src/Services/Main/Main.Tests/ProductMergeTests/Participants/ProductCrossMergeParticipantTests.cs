using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductCrossMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductCrossMergeParticipant>(fixture)
{
	protected override Product Target => Products[5];

	[Fact]
	public async Task RebuildsCrosses_DropsSelfReferencesAndDuplicates()
	{
		var (lower, higher, duplicate) = (Products[2].Id, Products[7].Id, Products[3].Id);
		lower.Should().BeLessThan(Target.Id);
		higher.Should().BeGreaterThan(Target.Id);

		await AddAsync(
			ProductCross.Create(Source.Id, lower),
			ProductCross.Create(Source.Id, higher),
			ProductCross.Create(Source.Id, duplicate),
			ProductCross.Create(Source.Id, Target.Id),
			ProductCross.Create(Target.Id, duplicate));

		(await CountAsync()).Should().Be(4);
		await MergeAsync();

		(await LoadAsync<ProductCross>())
			.Select(x => (x.LeftProductId, x.RightProductId))
			.Should()
			.BeEquivalentTo([(lower, Target.Id), (Target.Id, higher), Pair(Target.Id, duplicate)]);
	}

	private static (int, int) Pair(int left, int right) => (Math.Min(left, right), Math.Max(left, right));
}
