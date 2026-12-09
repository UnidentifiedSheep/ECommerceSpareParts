using FluentAssertions;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductCardMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductCardMergeParticipant>(fixture)
{
	[Fact]
	public async Task FillsMissingTargetFields_AndSumsPopularity()
	{
		Source.SetDescription("Source description");
		Source.SetPackingUnit(10);
		Source.SetPopularity(3);
		Target.SetDescription(null);
		Target.SetPackingUnit(2);
		Target.SetPopularity(4);
		await SaveAsync();

		await MergeAsync();

		var target = await LoadProductAsync(Target.Id);
		target.Description.Should().Be("Source description");
		target.PackingUnit.Should().Be(2);
		target.Popularity.Should().Be(7);
	}

	[Fact]
	public async Task MovesPair_WhenTargetHasNone()
	{
		var pair = Products[2];
		Source.PairWith(pair);
		await SaveAsync();

		await MergeAsync();

		(await LoadProductAsync(Target.Id)).PairId.Should().Be(pair.Id);
		(await LoadProductAsync(pair.Id)).PairId.Should().Be(Target.Id);
		(await LoadProductAsync(Source.Id)).PairId.Should().BeNull();
	}

	[Fact]
	public async Task KeepsTargetPair_WhenTargetAlreadyHasOne()
	{
		var (sourcePair, targetPair) = (Products[2], Products[3]);
		Source.PairWith(sourcePair);
		Target.PairWith(targetPair);
		await SaveAsync();

		await MergeAsync();

		(await LoadProductAsync(Target.Id)).PairId.Should().Be(targetPair.Id);
		(await LoadProductAsync(targetPair.Id)).PairId.Should().Be(Target.Id);
	}

	[Fact]
	public async Task KeepsPair_WhenSourceAndTargetArePaired()
	{
		Source.PairWith(Target);
		await SaveAsync();

		await MergeAsync();

		(await LoadProductAsync(Target.Id)).PairId.Should().Be(Source.Id);
	}

	private async Task SaveAsync()
	{
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();
	}

	private async Task<Product> LoadProductAsync(int id) => (await LoadAsync<Product>()).Single(x => x.Id == id);

	[Fact]
	public async Task Preview_MatchesMergedCard_AndWarnsAboutConflicts()
	{
		var (sourcePair, targetPair) = (Products[2], Products[3]);
		Source.SetDescription("Source description");
		Source.SetPackingUnit(10);
		Target.SetDescription(null);
		Target.SetPackingUnit(2);
		Source.PairWith(sourcePair);
		Target.PairWith(targetPair);
		await SaveAsync();

		var preview = await PreviewAsync();
		await MergeAsync();

		var target = await LoadProductAsync(Target.Id);
		preview.Sku.Should().Be(target.Sku.Value);
		preview.Name.Should().Be(target.Name.Value);
		preview.ProducerId.Should().Be(target.ProducerId);
		preview.Description.Should().Be(target.Description);
		preview.PackingUnit.Should().Be(target.PackingUnit);
		preview.ProductGroupId.Should().Be(target.ProductGroupId);
		preview.PairId.Should().Be(target.PairId);
		WarningKeys(preview).Should()
			.Contain([ProductMergeWarningPackingUnitDiffersMessage.Key, ProductMergeWarningSourcePairWillBeLostMessage.Key]);
	}

	[Fact]
	public async Task Preview_MovesSourcePair_WhenTargetHasNone()
	{
		Source.PairWith(Products[2]);
		await SaveAsync();

		var preview = await PreviewAsync();
		await MergeAsync();

		preview.PairId.Should().Be((await LoadProductAsync(Target.Id)).PairId).And.Be(Products[2].Id);
	}
}
