using FluentAssertions;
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
}
