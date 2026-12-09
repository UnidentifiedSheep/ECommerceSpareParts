using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductEanMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductEanMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesUniqueEans_AndDropsDuplicates()
	{
		await AddAsync(
			ProductEan.Create(Source.Id, "4600000000001"),
			ProductEan.Create(Source.Id, "4600000000002"),
			ProductEan.Create(Target.Id, "4600000000002"));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<ProductEan>())
			.Where(x => x.ProductId == Source.Id || x.ProductId == Target.Id)
			.Select(x => (x.ProductId, x.Ean))
			.Should()
			.BeEquivalentTo([(Target.Id, "4600000000001"), (Target.Id, "4600000000002")]);
	}

	[Fact]
	public async Task Preview_MatchesMergedEans()
	{
		await AddAsync(
			ProductEan.Create(Source.Id, "4600000000011"),
			ProductEan.Create(Source.Id, "4600000000012"),
			ProductEan.Create(Target.Id, "4600000000012"),
			ProductEan.Create(Target.Id, "4600000000013"));

		var preview = await PreviewAsync();
		await MergeAsync();

		preview.Eans.Should()
			.BeEquivalentTo((await LoadAsync<ProductEan>()).Where(x => x.ProductId == Target.Id).Select(x => x.Ean));
	}
}
