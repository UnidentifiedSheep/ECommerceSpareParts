using FluentAssertions;
using Search.Entities;
using Search.Enums;
using Search.Writer.Application.Merging;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Tests.Merging;

public class ProductStockMergeTests
{
	private static readonly DateTime Now = new(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void WarehouseUpdates_IgnoreDuplicatesAndCompareVersionsPerWarehouse()
	{
		var product = Merge(
			Snapshot(Now),
			Update("warehouse-a", 7, Now.AddSeconds(30)),
			Update("warehouse-b", 4, Now.AddSeconds(20)),
			Update("warehouse-a", 7, Now.AddSeconds(30)),
			Update("warehouse-a", 99, Now.AddSeconds(29)));

		product.Stocks.Should().BeEquivalentTo(new Dictionary<string, int> { ["warehouse-a"] = 7, ["warehouse-b"] = 4 });
		product.Stock.Should().Be(11L);
	}

	[Fact]
	public void DuplicateUpdate_ReturnsNoChange()
	{
		var product = Merge(Snapshot(Now), Update("warehouse-a", 7, Now.AddSeconds(1)));

		ProductMerger.Apply(product, Update("warehouse-a", 7, Now.AddSeconds(1))).Should().BeNull();
	}

	[Fact]
	public void ZeroUpdate_RemovesWarehouseAndRejectsOlderPositiveQuantity()
	{
		var product = Merge(
			Snapshot(Now),
			Update("warehouse-a", 5, Now.AddSeconds(1)),
			Update("warehouse-a", 0, Now.AddSeconds(3)),
			Update("warehouse-a", 10, Now.AddSeconds(2)));

		product.Stocks.Should().BeEmpty();
		product.Stock.Should().Be(0L);
	}

	[Fact]
	public void UpdateBeforeFullSnapshot_LeavesTotalUnknownUntilSnapshot()
	{
		var product = Merge(Update("warehouse-a", 5, Now.AddSeconds(20)));

		product.Stock.Should().BeNull();
		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Partial);

		product = Merge(product, Snapshot(Now));

		product.Stock.Should().Be(5L);
		product.Stocks.Should().BeEquivalentTo(new Dictionary<string, int> { ["warehouse-a"] = 5 });
		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Partial);
	}

	[Fact]
	public void UpdatesWithinSameMillisecond_UseExactTickOrdering()
	{
		var product = Merge(
			Snapshot(Now),
			Update("warehouse-a", 7, Now.AddTicks(2)),
			Update("warehouse-a", 99, Now.AddTicks(1)));

		product.Stock.Should().Be(7L);
		product.StockVersions["warehouse-a"].Should().Be(Now.AddTicks(2).Ticks);
		product.StockSnapshotVersion.Should().Be(Now.Ticks);
	}

	[Fact]
	public void FullSnapshot_ReplacesOldWarehousesAndEmptySnapshotClearsStock()
	{
		var product = Merge(
			Snapshot(Now, ("warehouse-a", 5), ("warehouse-b", 7)),
			Snapshot(Now.AddSeconds(1), ("warehouse-b", 3)));

		product.Stocks.Should().BeEquivalentTo(new Dictionary<string, int> { ["warehouse-b"] = 3 });
		product.Stock.Should().Be(3L);

		product = Merge(product, Snapshot(Now.AddSeconds(2)));

		product.Stocks.Should().BeEmpty();
		product.Stock.Should().Be(0L);
	}

	[Fact]
	public void DelayedSnapshot_PreservesNewerWarehouseValuesAndZeroRemovals()
	{
		var product = Merge(
			Snapshot(Now, ("warehouse-a", 10), ("warehouse-b", 20), ("removed-warehouse", 40)),
			Update("warehouse-a", 7, Now.AddSeconds(20)),
			Update("warehouse-b", 0, Now.AddSeconds(30)),
			Snapshot(Now.AddSeconds(10), ("warehouse-a", 100), ("warehouse-b", 100), ("warehouse-c", 3)),
			Update("warehouse-b", 50, Now.AddSeconds(25)),
			Snapshot(Now.AddSeconds(5), ("removed-warehouse", 999)));

		product.Stocks.Should().BeEquivalentTo(new Dictionary<string, int> { ["warehouse-a"] = 7, ["warehouse-c"] = 3 });
		product.Stock.Should().Be(10L);
		product.StockSnapshotVersion.Should().Be(Now.AddSeconds(10).Ticks);

		product = Merge(product, Snapshot(Now.AddSeconds(40)), Update("warehouse-a", 25, Now.AddSeconds(35)));

		product.Stocks.Should().BeEmpty();
		product.StockVersions.Should().BeEmpty();
		product.Stock.Should().Be(0L);
	}

	[Fact]
	public void StockUpdates_DoNotChangeReadiness()
	{
		var deleted = ProductMerger.Apply(
			null,
			new ProductCoreUpdate
			{
				ProductId = 1,
				UpdatedAt = Now,
				ReadinessStatus = ProductReadinessStatus.Deleted
			})!;

		var product = Merge(deleted, Snapshot(Now.AddSeconds(1)), Update("warehouse-a", 5, Now.AddSeconds(2)));

		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Deleted);
		product.Stock.Should().Be(5L);
	}

	[Theory]
	[InlineData("", 1)]
	[InlineData("warehouse-a", -1)]
	public void InvalidStock_IsRejected(string storage, int quantity)
		=> FluentActions.Invoking(() => ProductMerger.Apply(null, Update(storage, quantity, Now)))
			.Should()
			.Throw<ArgumentException>();

	private static Product Merge(params ProductStockUpdate[] updates) => Merge(null, updates);

	private static Product Merge(Product? product, params ProductStockUpdate[] updates)
	{
		foreach (var update in updates)
			product = ProductMerger.Apply(product, update) ?? product;
		return product!;
	}

	private static ProductStockUpdate Snapshot(DateTime occurredAt, params (string Storage, int Quantity)[] stocks)
		=> new(1, stocks.ToDictionary(stock => stock.Storage, stock => stock.Quantity), occurredAt, IsSnapshot: true);

	private static ProductStockUpdate Update(string storage, int quantity, DateTime occurredAt)
		=> new(1, new Dictionary<string, int> { [storage] = quantity }, occurredAt, IsSnapshot: false);
}
