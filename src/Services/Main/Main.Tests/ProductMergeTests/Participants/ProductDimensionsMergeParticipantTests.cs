using Enums.Units;
using FluentAssertions;
using Main.Entities.Product;
using Main.Entities.Product.Product;
using Main.Modules.Product.Persistence.ProductMerging;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductDimensionsMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductDimensionsMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesSizeAndWeight_WhenTargetHasNone()
	{
		await AddAsync(
			ProductSize.Create(Source.Id, 10, 20, 30, DimensionUnit.Centimeter),
			ProductWeight.Create(Source.Id, 2, WeightUnit.Kilogram));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<ProductSize>()).Should().ContainSingle(x => x.ProductId == Target.Id);
		(await LoadAsync<ProductWeight>()).Should().ContainSingle(x => x.ProductId == Target.Id);
		(await LoadAsync<ProductSize>()).Should().NotContain(x => x.ProductId == Source.Id);
		(await LoadAsync<ProductWeight>()).Should().NotContain(x => x.ProductId == Source.Id);
	}

	[Fact]
	public async Task KeepsTargetSizeAndWeight_AndDropsSource()
	{
		var targetSize = ProductSize.Create(Target.Id, 1, 2, 3, DimensionUnit.Centimeter);
		var targetWeight = ProductWeight.Create(Target.Id, 5, WeightUnit.Kilogram);
		await AddAsync(
			ProductSize.Create(Source.Id, 10, 20, 30, DimensionUnit.Centimeter),
			targetSize,
			ProductWeight.Create(Source.Id, 2, WeightUnit.Kilogram),
			targetWeight);

		await MergeAsync();

		(await LoadAsync<ProductSize>()).Single(x => x.ProductId == Target.Id).Length.Should().Be(targetSize.Length);
		(await LoadAsync<ProductWeight>()).Single(x => x.ProductId == Target.Id).Weight.Should().Be(targetWeight.Weight);
		(await LoadAsync<ProductSize>()).Should().NotContain(x => x.ProductId == Source.Id);
		(await LoadAsync<ProductWeight>()).Should().NotContain(x => x.ProductId == Source.Id);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Preview_MatchesMergedSizeAndWeight(bool targetHasDimensions)
	{
		await AddAsync(
			ProductSize.Create(Source.Id, 10, 20, 30, DimensionUnit.Centimeter),
			ProductWeight.Create(Source.Id, 2, WeightUnit.Kilogram));
		if (targetHasDimensions)
			await AddAsync(
				ProductSize.Create(Target.Id, 1, 2, 3, DimensionUnit.Centimeter),
				ProductWeight.Create(Target.Id, 5, WeightUnit.Kilogram));

		var preview = await PreviewAsync();
		await MergeAsync();

		var size = (await LoadAsync<ProductSize>()).Single(x => x.ProductId == Target.Id);
		var weight = (await LoadAsync<ProductWeight>()).Single(x => x.ProductId == Target.Id);
		preview.Size!.Length.Should().Be(size.Length);
		preview.Size.Unit.Should().Be(size.Unit);
		preview.Weight!.Weight.Should().Be(weight.Weight);
		WarningKeys(preview).Contains(ProductMergeWarningSourceSizeIgnoredMessage.Key).Should().Be(targetHasDimensions);
		WarningKeys(preview).Contains(ProductMergeWarningSourceWeightIgnoredMessage.Key).Should().Be(targetHasDimensions);
	}
}
