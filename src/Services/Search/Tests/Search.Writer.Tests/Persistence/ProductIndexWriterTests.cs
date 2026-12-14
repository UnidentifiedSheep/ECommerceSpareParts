using System.Globalization;
using FluentAssertions;
using Search.Entities;
using Search.Enums;
using Search.Index;
using Search.Index.Schemas;
using Search.Writer.Application.Models.ProductUpdates;
using Search.Writer.Persistence.Writers;

namespace Search.Writer.Tests.Persistence;

public sealed class ProductIndexWriterTests : IAsyncLifetime
{
	private static readonly ProductIndexSchema Schema = new();
	private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private TestIndex<Product> _index = null!;

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	private ProductIndexWriter Writer => new(_index.Host, Schema);

	public async ValueTask InitializeAsync() => _index = await TestIndex<Product>.Start(Schema);

	public ValueTask DisposeAsync() => _index.DisposeAsync();

	[Fact]
	public async Task ApplyUpdates_IsCommittedBeforeTaskCompletes()
	{
		await Writer.ApplyUpdates([Core(1, Now)], Token);

		_index.ReadCommitted().Should().ContainSingle().Which.Name.Should().Be("Product 1");
	}

	[Fact]
	public async Task SequentialUpdatesForOneProduct_AreMergedWithCommittedState()
	{
		await Writer.ApplyUpdates([Core(1, Now)], Token);
		await Writer.ApplyUpdates(
			[new ProductCharacteristicsUpdate { ProductId = 1, UpdatedAt = Now, Characteristics = [new ProductCharacteristic(3, "red", null)] }],
			Token);
		await Writer.ApplyUpdates([Core(1, Now.AddSeconds(-1)) with { Name = "Stale" }], Token);

		var product = _index.ReadCommitted().Should().ContainSingle().Subject;
		product.Name.Should().Be("Product 1");
		product.ReadinessStatus.Should().Be(ProductReadinessStatus.Ready);
		product.Characteristics.Should().ContainSingle();
	}

	[Fact]
	public async Task ConcurrentStockUpdatesForDifferentWarehouses_DoNotLoseValues()
	{
		await Writer.ApplyStockUpdates([new ProductStockUpdate(1, new Dictionary<string, int>(), Now, true)], Token);

		await Task.WhenAll(Enumerable.Range(1, 50).Select(warehouse => Writer.ApplyStockUpdates(
			[new ProductStockUpdate(1, new Dictionary<string, int> { [$"w{warehouse}"] = warehouse }, Now.AddSeconds(1), false)],
			Token)));

		var product = _index.ReadCommitted().Should().ContainSingle().Subject;
		product.Stocks.Should().HaveCount(50);
		product.Stock.Should().Be(Enumerable.Range(1, 50).Sum());
	}

	[Fact]
	public async Task InvalidOperation_FailsAloneWithoutBreakingConcurrentOperations()
	{
		var invalid = Writer.ApplyStockUpdates([new ProductStockUpdate(1, new Dictionary<string, int> { [""] = 1 }, Now, true)], Token);
		var valid = Writer.ApplyUpdates([Core(2, Now)], Token);

		await FluentActions.Awaiting(() => invalid).Should().ThrowAsync<ArgumentException>();
		await valid;
		_index.ReadCommitted().Should().ContainSingle().Which.Id.Should().Be(2);
	}

	[Fact]
	public async Task DeleteDeletedBefore_RemovesOnlyOldDeletedProducts()
	{
		var cutoff = Now;
		await Writer.ApplyUpdates(
			[
				Core(1, cutoff.AddDays(-1)) with { ReadinessStatus = ProductReadinessStatus.Deleted },
				Core(2, cutoff.AddDays(1)) with { ReadinessStatus = ProductReadinessStatus.Deleted },
				Core(3, cutoff.AddDays(-1))
			],
			Token);

		var deleted = await Writer.DeleteDeletedBefore(cutoff, Token);

		deleted.Should().Be(1);
		_index.ReadCommitted().Select(product => product.Id).Should().BeEquivalentTo([2, 3]);
		(await Writer.DeleteDeletedBefore(cutoff, Token)).Should().Be(0);
	}

	[Fact]
	public async Task DeleteDeletedBefore_KeepsOrderWithConcurrentUpdates()
	{
		var deletion = Core(1, Now.AddDays(-1)) with { ReadinessStatus = ProductReadinessStatus.Deleted };
		var update = Writer.ApplyUpdates([deletion], Token);
		var cleanup = Writer.DeleteDeletedBefore(Now, Token);
		var restore = Writer.ApplyUpdates([Core(1, Now)], Token);

		await Task.WhenAll(update, cleanup, restore);

		_index.ReadCommitted().Should().ContainSingle().Which.ReadinessStatus.Should().Be(ProductReadinessStatus.Ready);
	}

	[Fact]
	public async Task Restart_KeepsCommittedDocumentsAndSchemaVersion()
	{
		await Writer.ApplyUpdates([Core(1, Now)], Token);

		await _index.Restart();
		await Writer.ApplyUpdates([Core(1, Now.AddSeconds(1)) with { Name = "After restart" }], Token);

		_index.ReadCommitted().Should().ContainSingle().Which.Name.Should().Be("After restart");
		_index.ReadCommitData().Should().Contain(IndexCommitData.SchemaVersion, Schema.Version.ToString());
	}

	[Fact]
	public async Task Commit_StoresCommitTime()
	{
		await Writer.ApplyUpdates([Core(1, Now)], Token);

		var committedAt = long.Parse(_index.ReadCommitData()[IndexCommitData.CommittedAt], CultureInfo.InvariantCulture);
		DateTimeOffset.FromUnixTimeMilliseconds(committedAt).Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
	}

	[Fact]
	public async Task Commit_PublishesNewRevisionToReplicator()
	{
		var replicator = _index.Host.Replicator;
		var initial = replicator.CheckForUpdate(null);
		initial.Should().NotBeNull();
		replicator.Release(initial.Id);

		await Writer.ApplyUpdates([Core(1, Now)], Token);

		var update = replicator.CheckForUpdate(initial.Version);
		update.Should().NotBeNull();
		update.Version.Should().NotBe(initial.Version);
		replicator.Release(update.Id);
	}

	[Fact]
	public async Task Start_DeletesOlderVersionsOfSameIndexOnly()
	{
		var stale = $"{Schema.IndexName}-v{Schema.Version - 1}";
		var other = $"producers-v{Schema.Version - 1}";
		await using var index = await TestIndex<Product>.Start(
			Schema,
			root =>
			{
				Directory.CreateDirectory(Path.Combine(root, stale));
				Directory.CreateDirectory(Path.Combine(root, other));
			});

		Directory.Exists(Path.Combine(index.Root, stale)).Should().BeFalse();
		Directory.Exists(Path.Combine(index.Root, other)).Should().BeTrue();
		Directory.Exists(Path.Combine(index.Root, Schema.VersionedName)).Should().BeTrue();
	}

	private static ProductCoreUpdate Core(int id, DateTime updatedAt)
		=> new()
		{
			ProductId = id,
			UpdatedAt = updatedAt,
			Sku = $"SKU-{id}",
			NormalizedSku = $"sku{id}",
			Name = $"Product {id}",
			ProducerId = 1,
			ReadinessStatus = ProductReadinessStatus.Ready
		};
}
