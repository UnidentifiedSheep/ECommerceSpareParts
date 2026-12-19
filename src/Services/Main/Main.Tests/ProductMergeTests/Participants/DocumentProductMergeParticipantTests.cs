using Domain.CommonEntities.History;
using Domain.CommonEnums;
using FluentAssertions;
using Main.Entities;
using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Main.Entities.Purchase.Purchase;
using Main.Entities.Sale.Sale;
using Main.Entities.Storage.Storage;
using Main.Modules.Order.Persistence.ProductMerging;
using Main.Modules.Purchase.Persistence.ProductMerging;
using Main.Modules.Sale.Persistence.ProductMerging;
using Main.Modules.Storage.Persistence.ProductMerging;
using Microsoft.EntityFrameworkCore;
using Persistence.History;
using System.Text.Json;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Order;
using Tests.TestContexts.Purchase;
using Tests.TestContexts.Sale;
using Tests.TestContexts.Storage;

namespace Tests.ProductMergeTests.Participants;

public sealed class StorageProductMergeParticipantTests : ProductMergeParticipantTestsBase<StorageProductMergeParticipant>
{
	public StorageProductMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<StorageContentTestContext>();

	protected override int SourceId => GetContext<StorageContentTestContext>().StorageContents.First().ProductId;

	protected override int TargetId => Products.First(x => x.Id != SourceId).Id;

	[Fact]
	public async Task MovesStorageContents()
	{
		var expected = (await LoadAsync<StorageContent>()).Count(x => x.ProductId == SourceId);
		(await CountAsync()).Should().Be(expected);

		await MergeAsync();

		var contents = await LoadAsync<StorageContent>();
		contents.Should().NotContain(x => x.ProductId == SourceId);
		contents.Count(x => x.ProductId == TargetId).Should().BeGreaterThanOrEqualTo(expected);
	}
}

public sealed class PurchaseProductMergeParticipantTests : ProductMergeParticipantTestsBase<PurchaseProductMergeParticipant>
{
	public PurchaseProductMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<PurchaseTestContext>();

	protected override int SourceId => GetContext<PurchaseTestContext>().Product.Id;

	protected override int TargetId => Products.First(x => x.Id != SourceId).Id;

	[Fact]
	public async Task MovesPurchaseContents()
	{
		var expected = (await LoadAsync<PurchaseContent>()).Count(x => x.ProductId == SourceId);
		expected.Should().BePositive();
		(await CountAsync()).Should().Be(expected);

		await MergeAsync();

		var contents = await LoadAsync<PurchaseContent>();
		contents.Should().NotContain(x => x.ProductId == SourceId);
		contents.Count(x => x.ProductId == TargetId).Should().BeGreaterThanOrEqualTo(expected);
	}
}

public sealed class SaleProductMergeParticipantTests : ProductMergeParticipantTestsBase<SaleProductMergeParticipant>
{
	public SaleProductMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<SaleTestContext>();

	protected override int SourceId => GetContext<SaleTestContext>().Product.Id;

	protected override int TargetId => Products.First(x => x.Id != SourceId).Id;

	[Fact]
	public async Task MovesSaleContents()
	{
		var expected = (await LoadAsync<SaleContent>()).Count(x => x.ProductId == SourceId);
		expected.Should().BePositive();
		(await CountAsync()).Should().Be(expected);

		await MergeAsync();

		var contents = await LoadAsync<SaleContent>();
		contents.Should().NotContain(x => x.ProductId == SourceId);
		contents.Count(x => x.ProductId == TargetId).Should().BeGreaterThanOrEqualTo(expected);
	}
}

public sealed class OrderProductMergeParticipantTests : ProductMergeParticipantTestsBase<OrderProductMergeParticipant>
{
	public OrderProductMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<OrderTestContext>();

	protected override int TargetId => Products[2].Id;

	[Fact]
	public async Task MovesOrderItems()
	{
		var expected = (await LoadAsync<OrderItem>()).Count(x => x.ProductId == SourceId);
		expected.Should().BePositive();
		(await CountAsync()).Should().Be(expected);

		await MergeAsync();

		var items = await LoadAsync<OrderItem>();
		items.Should().NotContain(x => x.ProductId == SourceId);
		items.Count(x => x.ProductId == TargetId).Should().BeGreaterThanOrEqualTo(expected);
	}

	[Fact]
	public async Task WritesHistoryForEveryMovedItem()
	{
		var moved = (await LoadAsync<OrderItem>()).Where(x => x.ProductId == SourceId).ToList();
		await Context.Set<EntityHistory>().ExecuteDeleteAsync(CancellationToken);

		await MergeAsync();

		var histories = await LoadAsync<EntityHistory>();
		histories.Should().HaveCount(moved.Count);
		histories.Select(x => x.ChangeSetId).Distinct().Should().ContainSingle();
		foreach (var item in moved)
		{
			var history = histories.Single(x => x.EntityKey == $"[{item.Id}]");
			history.EntityType.Should().Be(nameof(OrderItem));
			history.AggregateType.Should().Be(nameof(Order));
			history.AggregateKey.Should().Be($"[\"{item.OrderId}\"]");
			history.Operation.Should().Be(EntityHistoryOperation.Update);
			var changes = (JsonElement)history.Changes;
			changes.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo("productId", "product");
			changes.GetProperty("productId").GetInt32().Should().Be(TargetId);
			changes.GetProperty("product").GetProperty("prev").GetInt32().Should().Be(SourceId);
			changes.GetProperty("product").GetProperty("new").GetInt32().Should().Be(TargetId);
			history.Reasons.Select(reason => reason.Code).Should().Equal(HistoryOrderProductMergedMessage.Key);
		}
	}

	[Fact]
	public async Task KeepsDuplicateProductsInOneOrder()
	{
		var order = GetContext<OrderTestContext>().ManualOrder;
		order.AddItem(TargetId, 1);
		await Context.SaveChangesInTransactionAsync(CancellationToken);

		await MergeAsync();

		(await LoadAsync<OrderItem>())
			.Where(x => x.OrderId == order.Id)
			.Select(x => x.ProductId)
			.Should()
			.Equal(TargetId, TargetId);
	}

	[Fact]
	public async Task NothingToMove_WritesNoHistory()
	{
		await MergeAsync();
		await Context.Set<EntityHistory>().ExecuteDeleteAsync(CancellationToken);

		await MergeAsync();

		(await LoadAsync<EntityHistory>()).Should().BeEmpty();
	}
}
