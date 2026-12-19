using Domain.CommonEnums;
using FluentAssertions;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Commands.Orders.ChangeOrderStatus;
using Main.Modules.Order.Application.Commands.Orders.UpsertOrder;
using Main.Modules.Order.Application.Orders.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.History;
using Security.Core.Interfaces;
using System.Text.Json;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Order;

namespace Tests.HandlersTests.Orders;

public class OrderHistoryTests : IntegrationTest
{
	private static readonly string[] ServiceFields = ["updatedAt", "whoUpdated", "createdAt", "whoCreated", "rowVersion"];

	public OrderHistoryTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<OrderTestContext>();

	private OrderTestContext Orders => GetContext<OrderTestContext>();

	private Guid ActorId => Scope.ServiceProvider.GetRequiredService<IUserContext>().UserId;

	[Fact]
	public async Task Create_WritesOrderAndItemsInOneChangeSet()
	{
		await ClearHistoryAsync();
		var productId = Orders.ManualOrder.Items[0].ProductId;
		var dto = new UpsertOrderDto
		{
			OrganizationId = Orders.ManualOrder.OrganizationId, CurrencyId = Orders.ManualOrder.CurrencyId,
			RowVersion = null,
			Items =
			[
				new UpsertOrderItemDto { ProductId = productId, Count = 2, UnitPrice = 10m },
				new UpsertOrderItemDto { ProductId = Orders.OnlineOrder.Items[1].ProductId, Count = 1 }
			]
		};

		var result = await Mediator.Send(new UpsertOrderCommand(dto), CancellationToken);

		var histories = await LoadAsync();
		histories.Should().HaveCount(3);
		histories.Should().OnlyContain(history =>
			history.Operation == EntityHistoryOperation.Create &&
			history.AggregateType == nameof(Order) &&
			history.AggregateKey == $"[\"{result.OrderId}\"]" &&
			history.ActorId == ActorId);
		histories.Select(history => history.ChangeSetId).Distinct().Should().ContainSingle();
		histories.Count(history => history.EntityType == nameof(OrderItem)).Should().Be(2);

		var item = histories.Single(history =>
			history.EntityType == nameof(OrderItem) && New(history, "count").GetInt32() == 2);
		New(item, "product").GetInt32().Should().Be(productId);
		ContextValue(item, "productId").GetInt32().Should().Be(productId);
		New(item, "unitPrice").GetDecimal().Should().Be(10m);
		Keys(item).Should().NotContain("orderId").And.NotContain("signedPrice");
		Diff(item, "count").TryGetProperty("prev", out _).Should().BeFalse();
	}

	[Fact]
	public async Task Update_WritesOnlyChangedFields()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		var originalCount = item.Count;
		await ClearHistoryAsync();

		await Mediator.Send(
			new UpsertOrderCommand(new UpsertOrderDto
			{
				Id = order.Id, RowVersion = order.RowVersion, OrganizationId = order.OrganizationId,
				UserId = order.UserId, CurrencyId = order.CurrencyId,
				Items =
				[
					new UpsertOrderItemDto
					{
						Id = item.Id, ProductId = item.ProductId, Count = originalCount + 1, UnitPrice = 95m
					}
				]
			}),
			CancellationToken);

		var histories = await LoadAsync();
		var itemHistory = histories.Single(history => history.EntityType == nameof(OrderItem));
		itemHistory.Operation.Should().Be(EntityHistoryOperation.Update);
		itemHistory.EntityKey.Should().Be($"[{item.Id}]");
		itemHistory.AggregateKey.Should().Be($"[\"{order.Id}\"]");
		Keys(itemHistory).Should().BeEquivalentTo("productId", "count", "unitPrice");
		ContextValue(itemHistory, "productId").GetInt32().Should().Be(item.ProductId);
		Old(itemHistory, "count").GetInt32().Should().Be(originalCount);
		New(itemHistory, "count").GetInt32().Should().Be(originalCount + 1);
		New(itemHistory, "unitPrice").GetDecimal().Should().Be(95m);
		histories.SelectMany(Keys).Should().NotContain(ServiceFields);
	}

	[Fact]
	public async Task RemovedItem_WritesDeleteWithOldValues()
	{
		var order = Orders.OnlineOrder;
		var retained = order.Items[0];
		var removed = order.Items[1];
		var removedId = removed.Id;
		var removedProductId = removed.ProductId;
		var removedCount = removed.Count;
		await ClearHistoryAsync();

		await Mediator.Send(
			new UpsertOrderCommand(new UpsertOrderDto
			{
				Id = order.Id, RowVersion = order.RowVersion, OrganizationId = order.OrganizationId,
				UserId = order.UserId, CurrencyId = order.CurrencyId,
				Items =
				[
					new UpsertOrderItemDto
					{
						Id = retained.Id, ProductId = retained.ProductId, Count = retained.Count,
						UnitPrice = retained.UnitPrice
					}
				]
			}),
			CancellationToken);

		var histories = await LoadAsync();
		var history = histories.Single(x => x.EntityType == nameof(OrderItem));
		history.Operation.Should().Be(EntityHistoryOperation.Delete);
		history.EntityKey.Should().Be($"[{removedId}]");
		Old(history, "product").GetInt32().Should().Be(removedProductId);
		Old(history, "count").GetInt32().Should().Be(removedCount);
		Diff(history, "count").TryGetProperty("new", out _).Should().BeFalse();
	}

	[Fact]
	public async Task Confirm_WritesStatusAndConfirmation()
	{
		var order = Orders.ManualOrder;
		await ClearHistoryAsync();

		await Mediator.Send(
			new ChangeOrderStatusCommand(
				order.Id,
				ActorId,
				OrderStatus.Confirmed,
				order.RowVersion),
			CancellationToken);

		var history = (await LoadAsync()).Single();
		history.EntityType.Should().Be(nameof(Order));
		history.Operation.Should().Be(EntityHistoryOperation.Update);
		Keys(history).Should().BeEquivalentTo("status", "confirmedByUserId");
		Old(history, "status").GetString().Should().Be(nameof(OrderStatus.Pending));
		New(history, "status").GetString().Should().Be(nameof(OrderStatus.Confirmed));
		New(history, "confirmedByUserId").GetGuid().Should().Be(ActorId);
		history.ActorId.Should().Be(ActorId);
	}

	private Task ClearHistoryAsync()
		=> Context.Set<EntityHistory>().ExecuteDeleteAsync(CancellationToken);

	private Task<List<EntityHistory>> LoadAsync()
		=> Context.Set<EntityHistory>().AsNoTracking().ToListAsync(CancellationToken);

	private static JsonElement Diff(EntityHistory history, string property)
		=> ((JsonElement)history.Changes).GetProperty(property);

	private static JsonElement ContextValue(EntityHistory history, string property) => Diff(history, property);

	private static JsonElement Old(EntityHistory history, string property) => Diff(history, property).GetProperty("prev");

	private static JsonElement New(EntityHistory history, string property) => Diff(history, property).GetProperty("new");

	private static IEnumerable<string> Keys(EntityHistory history)
		=> ((JsonElement)history.Changes).EnumerateObject().Select(property => property.Name);
}
