using Enums.Units;
using FluentAssertions;
using Search.Entities;
using Search.Enums;
using Search.Writer.Application.Merging;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Tests.Merging;

public class ProductFieldMergeTests
{
	private static readonly DateTime Timestamp = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void PartialUpdate_OnMissingProduct_CreatesPartialDocument()
	{
		var product = ProductMerger.Apply(null, Characteristics(Timestamp, new ProductCharacteristic(10, "12.5", 12.5m)));

		product!.Id.Should().Be(123);
		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Partial);
		product.Characteristics.Should().ContainSingle().Which.NumericValue.Should().Be(12.5m);
		product.CharacteristicsUpdatedAt.Should().Be(Timestamp);
	}

	[Fact]
	public void OutOfOrderUpdates_KeepNewestValuePerSection()
	{
		var product = Merge(
			Characteristics(Timestamp.AddSeconds(3), new ProductCharacteristic(10, "12.5", 12.5m)),
			Core(Timestamp.AddSeconds(1)),
			Characteristics(Timestamp.AddSeconds(2), new ProductCharacteristic(10, "999", 999)),
			Core(Timestamp.AddSeconds(4)) with { Name = "Updated product" });

		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Ready);
		product.Name.Should().Be("Updated product");
		product.Characteristics.Should().ContainSingle().Which.NumericValue.Should().Be(12.5m);
		product.CharacteristicsUpdatedAt.Should().Be(Timestamp.AddSeconds(3));
		product.ProductUpdatedAt.Should().Be(Timestamp.AddSeconds(4));
	}

	[Fact]
	public void UpdateWithSameOrOlderTimestamp_ReturnsNoChange()
	{
		var product = ProductMerger.Apply(null, Core(Timestamp))!;

		ProductMerger.Apply(product, Core(Timestamp) with { Name = "Same time" }).Should().BeNull();
		ProductMerger.Apply(product, Core(Timestamp.AddTicks(-1))).Should().BeNull();
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void DeletedProduct_IsNotResurrectedByOlderCoreOrNewerPartialUpdates(bool productExisted)
	{
		var updates = new List<ProductFieldUpdate>();
		if (productExisted) updates.Add(Core(Timestamp));
		updates.Add(Core(Timestamp.AddSeconds(2)) with { ReadinessStatus = ProductReadinessStatus.Deleted });
		updates.Add(Core(Timestamp.AddSeconds(1)));
		updates.Add(Characteristics(Timestamp.AddSeconds(3), new ProductCharacteristic(10, "12.5", 12.5m)));
		updates.Add(new ProductDimensionsUpdate
		{
			ProductId = 123,
			UpdatedAt = Timestamp.AddSeconds(3),
			Dimensions = new ProductDimensions { Length = 10, Width = 20, Height = 30, Unit = DimensionUnit.Millimeter }
		});
		updates.Add(new ProductWeightUpdate
		{
			ProductId = 123,
			UpdatedAt = Timestamp.AddSeconds(3),
			Weight = new ProductWeight { Value = 2, Unit = WeightUnit.Kilogram, WeightKg = 2 }
		});

		var product = Merge([.. updates]);

		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Deleted);
		product.Characteristics.Should().ContainSingle();
		product.Weight!.WeightKg.Should().Be(2);
	}

	[Fact]
	public void NullableSections_ClearDimensionsWeightAndProductGroup()
	{
		var product = Merge(
			Core(Timestamp) with { ProductGroupId = 5, Indicator = "A" },
			new ProductDimensionsUpdate
			{
				ProductId = 123,
				UpdatedAt = Timestamp,
				Dimensions = new ProductDimensions { Length = 10, Unit = DimensionUnit.Millimeter }
			},
			new ProductWeightUpdate
			{
				ProductId = 123,
				UpdatedAt = Timestamp,
				Weight = new ProductWeight { Value = 2, Unit = WeightUnit.Kilogram, WeightKg = 2 }
			},
			Core(Timestamp.AddTicks(1)),
			new ProductDimensionsUpdate { ProductId = 123, UpdatedAt = Timestamp.AddTicks(1), Dimensions = null },
			new ProductWeightUpdate { ProductId = 123, UpdatedAt = Timestamp.AddTicks(1), Weight = null });

		product.Dimensions.Should().BeNull();
		product.Weight.Should().BeNull();
		product.ProductGroupId.Should().BeNull();
		product.Indicator.Should().BeNull();
	}

	[Fact]
	public void EmptyCharacteristicsUpdate_ClearsCharacteristics()
	{
		var product = Merge(
			Characteristics(Timestamp, new ProductCharacteristic(10, "red", null)),
			Characteristics(Timestamp.AddSeconds(1)));

		product.Characteristics.Should().BeEmpty();
	}

	[Fact]
	public void NonUtcTimestamp_IsRejected()
	{
		var update = Core(DateTime.SpecifyKind(Timestamp, DateTimeKind.Unspecified));

		FluentActions.Invoking(() => ProductMerger.Apply(null, update)).Should().Throw<ArgumentException>();
	}

	private static Product Merge(params ProductFieldUpdate[] updates)
	{
		Product? product = null;
		foreach (var update in updates)
			product = ProductMerger.Apply(product, update) ?? product;
		return product!;
	}

	private static ProductCoreUpdate Core(DateTime updatedAt)
		=> new()
		{
			ProductId = 123,
			UpdatedAt = updatedAt,
			Sku = "OC-90",
			NormalizedSku = "oc90",
			Name = "Oil filter",
			ProducerId = 7,
			ProductGroupId = null,
			Indicator = null,
			ReadinessStatus = ProductReadinessStatus.Ready
		};

	private static ProductCharacteristicsUpdate Characteristics(
		DateTime updatedAt,
		params ProductCharacteristic[] characteristics)
		=> new() { ProductId = 123, UpdatedAt = updatedAt, Characteristics = characteristics };
}
