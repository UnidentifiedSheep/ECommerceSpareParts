using FluentAssertions;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductCharacteristicMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductCharacteristicMergeParticipant>(fixture)
{
	[Fact]
	public async Task AddsMissingCharacteristics_AndKeepsTargetValues()
	{
		var color = Characteristic.Create("Merge color");
		var material = Characteristic.Create("Merge material");
		await AddAsync(color, material);
		await AddAsync(
			ProductCharacteristic.Create(Source.Id, color.Id, "red"),
			ProductCharacteristic.Create(Source.Id, material.Id, "steel"),
			ProductCharacteristic.Create(Target.Id, material.Id, "aluminium"));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<ProductCharacteristic>())
			.Where(x => x.ProductId == Source.Id || x.ProductId == Target.Id)
			.Select(x => (x.ProductId, x.CharacteristicId, x.Value))
			.Should()
			.BeEquivalentTo([(Target.Id, color.Id, "red"), (Target.Id, material.Id, "aluminium")]);
	}

	[Fact]
	public async Task Preview_MatchesMergedCharacteristics_AndWarnsAboutDifferentValues()
	{
		var color = Characteristic.Create("Preview color");
		var material = Characteristic.Create("Preview material");
		await AddAsync(color, material);
		await AddAsync(
			ProductCharacteristic.Create(Source.Id, color.Id, "red"),
			ProductCharacteristic.Create(Source.Id, material.Id, "steel"),
			ProductCharacteristic.Create(Target.Id, material.Id, "aluminium"));

		var preview = await PreviewAsync();
		await MergeAsync();

		preview.Characteristics.Select(x => (x.Characteristic.Id, x.Value))
			.Should()
			.BeEquivalentTo(
				(await LoadAsync<ProductCharacteristic>())
				.Where(x => x.ProductId == Target.Id)
				.Select(x => (x.CharacteristicId, x.Value)));
		WarningKeys(preview).Should().Contain(ProductMergeWarningCharacteristicValuesDifferMessage.Key);
	}
}
