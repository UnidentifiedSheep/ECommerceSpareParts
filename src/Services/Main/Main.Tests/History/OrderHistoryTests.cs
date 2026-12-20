using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Interfaces.Persistence;
using Domain.Keys;
using FluentAssertions;
using Main.Entities;
using Main.Entities.History;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Main.Entities.Product.Stock;
using Main.Entities.Sale.Sale;
using Main.Entities.Storage.Enums;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.Order.Application.Commands.Orders.IssueOrders;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Sale.Application.Commands.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Security.Core.Interfaces;
using Tests.DataBuilders.Storage;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Order;
using Tests.TestContexts.Storage;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.History;

public sealed class OrderHistoryTests : IntegrationTest
{
	public OrderHistoryTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<OrderTestContext>();
		RegisterBasicContext<StorageTestContext>();
		RegisterBasicContext<CurrencyRatesTestContext>();
	}

	private OrderTestContext Orders => GetContext<OrderTestContext>();

	private Guid ActorId => Scope.ServiceProvider.GetRequiredService<IUserContext>().UserId;

	private string Warehouse
		=> GetContext<StorageTestContext>().Storages.First(x => x.Type == StorageType.Warehouse).Code;

	[Fact]
	public async Task Create_WritesOrderAndItemsWithStoreKeysInOneChangeSet()
	{
		await ClearHistoryAsync();
		var source = Orders.ManualOrder;
		var order = DomainOrder.CreateManual(source.OrganizationId, null, source.CurrencyId);
		var item = order.AddItem(source.Items[0].ProductId, 2, 10m);

		await SaveInTransactionAsync(() => Context.Add(order));

		var changeSet = (await LoadAsync()).Should().ContainSingle().Subject;
		changeSet.ActorId.Should().Be(ActorId);
		changeSet.Changes.Should().HaveCount(2)
			.And.OnlyContain(change =>
				change.Operation == EntityChangeOperation.Create &&
				change.Aggregate == EntityReference.For<DomainOrder, Guid>(order.Id));
		var itemChange = changeSet.Changes.Single(change => change.Entity == EntityReference.For<OrderItem, int>(item.Id));
		item.Id.Should().BePositive();
		itemChange.Data.Fields.GetProperty("productId").GetInt32().Should().Be(item.ProductId);
		New(itemChange, "count").GetInt32().Should().Be(2);
		New(itemChange, "unitPrice").GetDecimal().Should().Be(10m);
		Diff(itemChange, "count").TryGetProperty("prev", out _).Should().BeFalse();
	}

	[Fact]
	public async Task Update_WritesOnlyChangedTrackedFields()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		var count = item.Count;
		await ClearHistoryAsync();

		await SaveInTransactionAsync(() => order.ChangeItemCount(item, count + 1));

		var change = (await LoadAsync()).Single().Changes.Single();
		change.Operation.Should().Be(EntityChangeOperation.Update);
		change.Entity.Should().Be(EntityReference.For<OrderItem, int>(item.Id));
		Keys(change).Should().BeEquivalentTo("productId", "count");
		Old(change, "count").GetInt32().Should().Be(count);
		New(change, "count").GetInt32().Should().Be(count + 1);
	}

	[Fact]
	public async Task PriceChange_WritesPriceAndOrigin()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		await SaveInTransactionAsync(() => order.ChangeItemPrice(item, null, null));
		await ClearHistoryAsync();

		await SaveInTransactionAsync(() => order.ChangeItemPrice(item, 123.45m, null));

		var change = (await LoadAsync()).Single().Changes.Single();
		Keys(change).Should().BeEquivalentTo("productId", "unitPrice", "priceOrigin");
		New(change, "unitPrice").GetDecimal().Should().Be(123.45m);
		Old(change, "priceOrigin").GetString().Should().Be(nameof(PriceOrigin.None));
		New(change, "priceOrigin").GetString().Should().Be(nameof(PriceOrigin.Manual));
	}

	[Fact]
	public async Task Update_UntrackedField_WritesNothing()
	{
		var order = Orders.ManualOrder;
		await ClearHistoryAsync();

		await SaveInTransactionAsync(() => Context.Entry(order).Property(x => x.Source).CurrentValue = OrderSource.Online);

		(await LoadAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task RemoveItem_WritesDeleteWithOldValues()
	{
		var order = Orders.OnlineOrder;
		var item = order.Items[1];
		var (id, productId, count) = (item.Id, item.ProductId, item.Count);
		await ClearHistoryAsync();

		await SaveInTransactionAsync(() => order.RemoveItem(item));

		var change = (await LoadAsync()).Single().Changes.Single();
		change.Operation.Should().Be(EntityChangeOperation.Delete);
		change.Entity.Should().Be(EntityReference.For<OrderItem, int>(id));
		change.Aggregate.Should().Be(EntityReference.For<DomainOrder, Guid>(order.Id));
		Old(change, "product").GetInt32().Should().Be(productId);
		Old(change, "count").GetInt32().Should().Be(count);
		Diff(change, "count").TryGetProperty("new", out _).Should().BeFalse();
	}

	[Fact]
	public async Task FullIssue_WritesFulfillmentUnderOrderAndCompletionReason()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		await ClearHistoryAsync();

		await IssueAsync(order, item, item.Count);

		var changes = (await LoadAsync()).Should().ContainSingle().Subject.Changes;
		var fulfillment = changes.Single(change => change.Entity.Type == nameof(OrderFulfillment));
		fulfillment.Operation.Should().Be(EntityChangeOperation.Create);
		fulfillment.Aggregate.Should().Be(EntityReference.For<DomainOrder, Guid>(order.Id));
		New(fulfillment, "quantity").GetInt32().Should().Be(item.Count);
		fulfillment.Data.Reasons.Should().BeEmpty();
		var orderChange = changes.Single(change => change.Entity == EntityReference.For<DomainOrder, Guid>(order.Id));
		New(orderChange, "status").GetString().Should().Be(nameof(OrderStatus.Completed));
		orderChange.Data.Reasons.Select(reason => reason.MessageKey).Should().Equal(HistoryOrderCompletedAutoMessage.Key);
	}

	[Fact]
	public async Task DeletingSale_WritesFulfillmentDeleteAndReopenReason()
	{
		var order = Orders.ConfirmedOrder;
		var item = order.Items[0];
		await SeedStockAsync(item.ProductId, 10);
		var result = await IssueAsync(order, item, item.Count);
		var sale = await Context.Set<Sale>().AsNoTracking().SingleAsync(x => x.Id == result.SaleId, CancellationToken);
		await ClearHistoryAsync();

		await Mediator.Send(new DeleteSaleCommand(sale.Id, sale.RowVersion), CancellationToken);

		var changes = (await LoadAsync()).SelectMany(changeSet => changeSet.Changes).ToList();
		var fulfillment = changes.Single(change => change.Entity.Type == nameof(OrderFulfillment));
		fulfillment.Operation.Should().Be(EntityChangeOperation.Delete);
		fulfillment.Aggregate.Should().Be(EntityReference.For<DomainOrder, Guid>(order.Id));
		fulfillment.Data.Reasons.Select(reason => reason.MessageKey).Should().Equal(HistoryOrderReturnedMessage.Key);
		changes.Single(change => change.Entity == EntityReference.For<DomainOrder, Guid>(order.Id))
			.Data.Reasons.Select(reason => reason.MessageKey).Should().Equal(HistoryOrderReopenedAutoMessage.Key);
	}

	[Fact]
	public async Task SeveralSaves_InOneTransaction_WriteOneChangeSet()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		await ClearHistoryAsync();

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			order.ChangeItemCount(item, item.Count + 1);
			await Context.SaveChangesAsync(CancellationToken);
			order.ChangeItemPrice(item, 77m, null);
			await Context.SaveChangesAsync(CancellationToken);
			await transaction.CommitAsync(CancellationToken);
		}

		(await LoadAsync()).Should().ContainSingle().Which.Changes.Should().HaveCount(2);
	}

	[Fact]
	public async Task Save_WithoutTransaction_Throws()
	{
		var order = Orders.ManualOrder;
		order.ChangeItemCount(order.Items[0], order.Items[0].Count + 1);

		var act = () => Context.SaveChangesAsync(CancellationToken);

		await act.Should().ThrowAsync<InvalidOperationException>();
	}

	[Fact]
	public async Task Rollback_WritesNothing()
	{
		var order = Orders.ManualOrder;
		await ClearHistoryAsync();

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			order.ChangeItemCount(order.Items[0], order.Items[0].Count + 1);
			await Context.SaveChangesAsync(CancellationToken);
			await transaction.RollbackAsync(CancellationToken);
		}

		(await LoadAsync()).Should().BeEmpty();
	}

	[Fact]
	public async Task RetriedTransaction_KeepsOnlyLastAttempt()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		var attempt = 0;
		await ClearHistoryAsync();

		await Scope.ServiceProvider.GetRequiredService<IUnitOfWork>().ExecuteWithTransaction(
			new TransactionalAttribute(retryCount: 1),
			async () =>
			{
				if (++attempt == 1)
				{
					order.ChangeItemCount(item, item.Count + 1);
					await Context.SaveChangesAsync(CancellationToken);
					throw new DbUpdateConcurrencyException();
				}

				var reloaded = await Context.Set<DomainOrder>()
					.Include(x => x.Items)
					.SingleAsync(x => x.Id == order.Id, CancellationToken);
				reloaded.ChangeItemPrice(reloaded.Items.Single(x => x.Id == item.Id), 55m, null);
				await Context.SaveChangesAsync(CancellationToken);
			},
			CancellationToken);

		attempt.Should().Be(2);
		var change = (await LoadAsync()).Should().ContainSingle().Subject.Changes.Should().ContainSingle().Subject;
		Keys(change).Should().Contain("unitPrice").And.NotContain("count");
	}

	[Fact]
	public async Task Writer_RecordsIntoCurrentChangeSet()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		var writer = Scope.ServiceProvider.GetRequiredService<IEntityHistoryWriter>();
		await ClearHistoryAsync();

		await using (var transaction = await Context.Database.BeginTransactionAsync(CancellationToken))
		{
			order.ChangeItemCount(item, item.Count + 1);
			await Context.SaveChangesAsync(CancellationToken);
			writer.Updated(
				item,
				order,
				new OrderItemHistory { ProductId = item.ProductId, Product = new Diff<int?>(1, item.ProductId) },
				HistoryOrderProductMergedMessage.Instance);
			await transaction.CommitAsync(CancellationToken);
		}

		var changeSet = (await LoadAsync()).Should().ContainSingle().Subject;
		changeSet.Changes.Should().HaveCount(2);
		changeSet.Changes.Should().ContainSingle(change => change.Data.Reasons.Count == 1)
			.Which.Data.Fields.GetProperty("product").GetProperty("prev").GetInt32().Should().Be(1);
	}

	[Fact]
	public void Writer_WithoutTransaction_Throws()
	{
		var order = Orders.ManualOrder;
		var writer = Scope.ServiceProvider.GetRequiredService<IEntityHistoryWriter>();

		var act = () => writer.Updated(order.Items[0], order, new OrderItemHistory());

		act.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public async Task Writer_WithForeignModel_Throws()
	{
		var order = Orders.ManualOrder;
		var writer = Scope.ServiceProvider.GetRequiredService<IEntityHistoryWriter>();
		await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);

		var act = () => writer.Updated(order.Items[0], order, new OrderHistory());

		act.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public async Task EntityWithoutConfiguration_SavesWithoutTransaction()
	{
		await ClearHistoryAsync();
		var product = Orders.ManualOrder.Items[0].ProductId;

		await Context.AddAsync(ProductStock.Create(Warehouse, product, 1), CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);

		(await LoadAsync()).Should().BeEmpty();
	}

	private async Task SaveInTransactionAsync(Action change)
	{
		await using var transaction = await Context.Database.BeginTransactionAsync(CancellationToken);
		change();
		await Context.SaveChangesAsync(CancellationToken);
		await transaction.CommitAsync(CancellationToken);
	}

	private Task<IssueOrdersResult> IssueAsync(DomainOrder order, OrderItem item, int quantity)
		=> Mediator.Send(
			new IssueOrdersCommand(
				order.OrganizationId,
				Orders.OtherUser.Id,
				Warehouse,
				DateTime.UtcNow,
				[new IssueOrderDto { OrderId = order.Id, RowVersion = order.RowVersion, Items = [new IssueOrderItemDto { OrderItemId = item.Id, Quantity = quantity }] }],
				[],
				ForcePayment: true),
			CancellationToken);

	private async Task SeedStockAsync(int productId, int count)
	{
		var content = new StorageContentBuilder(Faker)
			.WithProductIds(productId)
			.WithCount(count)
			.WithStorageCode(Warehouse)
			.WithCurrencyId(GetContext<CurrencyTestContext>().Currencies[0].Id)
			.Build();
		await Context.AddAsync(content, CancellationToken);
		await Context.AddAsync(ProductStock.Create(Warehouse, productId, count), CancellationToken);
		await Context.SaveChangesInTransactionAsync(CancellationToken);
	}

	private Task ClearHistoryAsync() => Context.Set<ChangeSet>().ExecuteDeleteAsync(CancellationToken);

	private Task<List<ChangeSet>> LoadAsync()
		=> Context.Set<ChangeSet>().AsNoTracking().Include(changeSet => changeSet.Changes).ToListAsync(CancellationToken);

	private static JsonElement Diff(EntityChange change, string field) => change.Data.Fields.GetProperty(field);

	private static JsonElement Old(EntityChange change, string field) => Diff(change, field).GetProperty("prev");

	private static JsonElement New(EntityChange change, string field) => Diff(change, field).GetProperty("new");

	private static IEnumerable<string> Keys(EntityChange change)
		=> change.Data.Fields.EnumerateObject().Select(property => property.Name);
}
