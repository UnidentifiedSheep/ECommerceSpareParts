using Application.Common.Models;
using Domain.CommonEnums;
using Enums;
using FluentAssertions;
using Main.Entities.Auth;
using Main.Entities.Order.Enums.Orders;
using Main.Entities.Order.Order;
using Main.Modules.Order.Application.Commands.Orders.ChangeOrderStatus;
using Main.Modules.Order.Application.Commands.Orders.UpsertOrder;
using Main.Modules.Order.Application.Orders.Dtos;
using Main.Modules.Order.Application.Queries.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.History;
using Security.Core.Interfaces;
using System.Text.Json;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Currency;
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
		New(item, "productId").GetInt32().Should().Be(productId);
		New(item, "unitPrice").GetDecimal().Should().Be(10m);
		item.Changes.Keys.Should().NotContain("orderId").And.NotContain("signedPrice");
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
		itemHistory.Changes.Keys.Should().BeEquivalentTo("count", "unitPrice");
		Old(itemHistory, "count").GetInt32().Should().Be(originalCount);
		New(itemHistory, "count").GetInt32().Should().Be(originalCount + 1);
		New(itemHistory, "unitPrice").GetDecimal().Should().Be(95m);
		histories.SelectMany(history => history.Changes.Keys).Should().NotContain(ServiceFields);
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
		histories.Single(x => x.EntityType == nameof(Order)).Reasons.Should().ContainSingle()
			.Which.Code.Should().Be("history.order.item.removed");
		history.EntityKey.Should().Be($"[{removedId}]");
		Old(history, "productId").GetInt32().Should().Be(removedProductId);
		Old(history, "count").GetInt32().Should().Be(removedCount);
		history.Changes["count"].New.Should().BeNull();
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
		history.Changes.Keys.Should().BeEquivalentTo("status", "confirmedAt", "confirmedByUserId");
		Old(history, "status").GetString().Should().Be(nameof(OrderStatus.Pending));
		New(history, "status").GetString().Should().Be(nameof(OrderStatus.Confirmed));
		New(history, "confirmedByUserId").GetGuid().Should().Be(ActorId);
		history.ActorId.Should().Be(ActorId);
	}

	[Fact]
	public async Task Activity_ResolvesReferencesOfDifferentTypes()
	{
		var order = Orders.ManualOrder;
		var item = order.Items[0];
		var currencies = GetContext<CurrencyTestContext>().Currencies;
		var newCurrency = currencies.First(currency => currency.Id != order.CurrencyId);
		var oldCurrency = currencies.Single(currency => currency.Id == order.CurrencyId);
		((UserContextMock)Scope.ServiceProvider.GetRequiredService<IUserContext>())
			.SetPermissions([Permission.ToNormalizedPermission(PermissionCodes.ORDERS_GET)]);

		await Mediator.Send(
			new UpsertOrderCommand(new UpsertOrderDto
			{
				Id = order.Id, RowVersion = order.RowVersion, OrganizationId = order.OrganizationId,
				UserId = order.UserId, CurrencyId = newCurrency.Id,
				Items =
				[
					new UpsertOrderItemDto
					{
						Id = item.Id, ProductId = item.ProductId, Count = item.Count, UnitPrice = item.UnitPrice
					}
				]
			}),
			CancellationToken);

		var activities = (await Mediator.Send(
				new GetOrderActivityQuery(order.Id, new Pagination(0, 10)),
				CancellationToken))
			.Activities;

		activities[0].Reason.Code.Should().Be("history.order.currency.changed");
		activities[0].Text.Should().Contain(oldCurrency.Code).And.Contain(newCurrency.Code);
		activities.Should().Contain(activity => activity.Reason.Code == "history.order.item.added");
		activities.Should().OnlyContain(activity => !activity.Text.Contains('#') && !activity.Text.Contains('{'));
	}

	private Task ClearHistoryAsync()
		=> Context.Set<EntityHistory>().ExecuteDeleteAsync(CancellationToken);

	private Task<List<EntityHistory>> LoadAsync()
		=> Context.Set<EntityHistory>().AsNoTracking().ToListAsync(CancellationToken);

	private static JsonElement Old(EntityHistory history, string property)
		=> (JsonElement)history.Changes[property].Old!;

	private static JsonElement New(EntityHistory history, string property)
		=> (JsonElement)history.Changes[property].New!;
}
